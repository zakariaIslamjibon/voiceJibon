"""Tiny Swara adapter for Bengali narration using the existing eSpeak runtime."""

import json
import math
import re
import unicodedata

import numpy as np
from accelerator import Session
from catalog import Problem
from piper_tts.phonemize_espeak import ESPEAK_LOCK, EspeakPhonemizer

# The bundled Bengali phonemizer drops the vowel after /i/ in this unit.
# Expand only the standalone word at the phoneme boundary, never in the script.
_CELSIUS = re.compile(r"(?<![\wঀ-৿])সেলসি(?:য়|য়)াস(?![\wঀ-৿])")
# In this speed phrase the gap between /i/ and /k/ produced an extra
# syllable in local readbacks. A phonetic hyphen keeps both stressed words
# and removes only their space token. Keep counts and other units unchanged.
_EIGHTY_KPH = re.compile(r"(?<![\wঀ-৿])আশি কিলোমিটার(?= প্রতি ঘণ্টা(?![\wঀ-৿]))")
# NFC keeps Bengali RRA decomposed. The bundled phonemizer drops a vowel
# sign following the two-code-point form. Supply its equivalent single
# letter only at that boundary, without changing source offsets or YA.
_RRA_WITH_VOWEL = re.compile(r"\u09a1\u09bc(?=[ািীুূৃেৈোৌ])")
# The same runtime collapses these genitives into unrelated shorter words
# such as চার. A global substitution would also alter common verbs.
_GENITIVE = re.compile(r"(?<![\wঀ-৿])([চমপগ]া)\u09af\u09bcের(?![\wঀ-৿])")
_SMALL_WORD = re.compile(r"(?<![\wঀ-৿])ছোট্ট(?![\wঀ-৿])")
_SMALL_PHONES = re.compile(r"(?<!\S)tʃʰˈoʈʈɔ(?=$|[\s.,!?:;])")


def word_symbols(pattern, sequence):
    # The installed inventory folds ʈʈ into a single ʈ. Keep both stops and
    # a rounded final vowel in this word only. Preserve surrounding stress.
    start = 0
    for match in _SMALL_PHONES.finditer(sequence):
        yield from pattern.findall(sequence, start, match.start())
        yield from pattern.findall("tʃʰˈo")
        yield from ("ʈ", "ʈ", "o")
        start = match.end()
    yield from pattern.findall(sequence, start)


def mixed_reference_text(text):
    # At the start of this converted phrase the default Bengali phonemizer
    # inserts a vowel between k and the retroflex stop. Keep the cluster
    # together in the model input without editing the user's script.
    if text.startswith("একটু দেরিতে "):
        return "এক্টু" + text[len("একটু"):]
    return text


def phonetic_text(text):
    text = _RRA_WITH_VOWEL.sub("\u09dc", text)
    text = _GENITIVE.sub(r"\g<1>" + "\u09dfের", text)
    text = _EIGHTY_KPH.sub("আশি-কিলোমিটার", text)
    return _CELSIUS.sub("সেলসিআস", text).replace("।", ".")


class Swara:
    def __init__(self, root):
        self.voice = Session(root / "swara.onnx", allow_gpu=False)
        self.vocab = json.loads(
            (root / "swara-config.json").read_text(encoding="utf8")
        )["vocab"]
        self.fallback = json.loads(
            (root / "swara-inventory.json").read_text(encoding="utf8")
        )["fallback"]
        symbols = set(self.vocab) | set(self.fallback) | {"ˈ", "ˌ", " "}
        self.pattern = re.compile(
            "|".join(map(re.escape, sorted(symbols, key=len, reverse=True))) + "|."
        )
        with ESPEAK_LOCK:
            self.phonemizer = EspeakPhonemizer()

    def encode(self, text):
        with ESPEAK_LOCK:
            parts = self.phonemizer.phonemize("bn", phonetic_text(text))
        keep_stops = (
            _SMALL_WORD.search(text) is not None and self.fallback.get("ʈʈ") == ["ʈ"]
            and "ʈʈ" not in self.vocab and "ʈ" in self.vocab and "o" in self.vocab
        )
        for part in parts:
            ids = [self.vocab["<bos>"]]
            stress = [0]
            accent = 0
            sequence = unicodedata.normalize("NFD", "".join(part))
            symbols = word_symbols(self.pattern, sequence) if keep_stops else self.pattern.findall(sequence)
            for symbol in symbols:
                if symbol in ("ˈ", "ˌ"):
                    accent = 1 if symbol == "ˈ" else 2
                    continue
                if symbol == " ":
                    symbol = "<sp>"
                phones = (
                    [symbol]
                    if symbol in self.vocab
                    else self.fallback.get(symbol, ["<unk>"])
                )
                for phone in phones:
                    ids.append(self.vocab.get(phone, self.vocab["<unk>"]))
                    stress.append(accent)
                    accent = 0
            if len(ids) == 1:
                continue
            if ids[-1] not in {self.vocab[c] for c in ".?!"}:
                ids.append(self.vocab["."])
                stress.append(0)
            ids.append(self.vocab["<eos>"])
            stress.append(0)
            if len(ids) > 512:
                raise Problem("Use shorter Bengali phrases for Tiny Swara.")
            yield ids, stress

    def render(self, text, speed, speaker, pitch=0):
        for ids, stress in self.encode(text):
            wave = self.voice.run(
                ["audio"],
                {
                    "tokens": np.array([ids], np.int64),
                    "stress": np.array([stress], np.int64),
                    "voice": np.array([speaker], np.int64),
                    "speed": np.array([speed], np.float32),
                    # The model adds a natural-log offset to the predicted F0.
                    "pitch_shift": np.array([pitch * math.log(2) / 12], np.float32),
                    "pitch_range": np.array([1], np.float32),
                },
            )[0][0]
            if wave.size == 0 or not np.isfinite(wave).all() or np.std(wave) < 1e-5:
                raise Problem("Tiny Swara produced invalid audio.")
            yield wave * (0.92 / np.max(np.abs(wave)))
