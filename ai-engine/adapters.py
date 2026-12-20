import json
import re
import unicodedata

import numpy as np
import soundfile as sf
from accelerator import Session
from bangla_text import abbreviations, normalize
from catalog import EN, Problem, installed
from piper_tts import PiperConfig, PiperVoice, SynthesisConfig
from swara import Swara


def session(path, *, allow_gpu=True):
    return Session(path, allow_gpu=allow_gpu)


def chunks(text, voice):
    text = unicodedata.normalize("NFC", text.strip())
    text = abbreviations(re.sub(r"(?i)\bDr\.\s+", "Doctor ", text))
    if voice == "en" and re.search("[ঀ-৿]", text):
        raise Problem("Choose Auto or Bengali for Bengali text.")
    if voice == "bn" and re.search("[a-zA-Z]", text):
        raise Problem("Choose Auto for mixed English and Bengali.")
    for line in re.split(r"\n+|(?<=[.!?।])\s+", text):
        last = "bn" if re.search("[ঀ-৿]", line) else "en"
        part = ""
        for word in line.split():
            lang = voice
            if voice == "auto":
                lang = (
                    "bn"
                    if re.search("[ঀ-৿]", word)
                    else "en"
                    if re.search("[a-zA-Z]", word)
                    else last
                )
            for token in normalize(word).split() if lang == "bn" else [word]:
                if part and (last != lang or len(part) + len(token) > 210):
                    yield last, part.strip()
                    part = ""
                while len(token) > 210:
                    yield lang, token[:210]
                    token = token[210:]
                part += token + " "
                last = lang
        if part.strip() and any(c.isalnum() for c in part):
            yield last, part.strip()


def resample(y, rate):
    if rate == 22050:
        return y
    x = np.arange(len(y))
    return np.interp(np.arange(0, len(y), rate / 22050), x, y).astype("float32")


class English:
    def __init__(self, root):
        config = json.loads((root / (EN + ".json")).read_text(encoding="utf8"))
        self.voice = PiperVoice(
            config=PiperConfig.from_dict(config), session=session(root / EN)
        )

    def render(self, text, speed):
        for a in self.voice.synthesize(text, SynthesisConfig(length_scale=1 / speed)):
            yield a.audio_float_array


class Bengali:
    def __init__(self, root):
        self.voice = session(root / "model.onnx")
        self.vocab = json.loads((root / "vocab.json").read_text(encoding="utf8"))

    def render(self, text, speed):
        ids = [0]
        for c in unicodedata.normalize("NFC", text):
            if c in self.vocab:
                ids.extend([self.vocab[c], 0])
        if len(ids) < 3:
            raise Problem("No supported Bengali characters.")
        x = np.array([ids], np.int64)
        audio = self.voice.run(
            ["waveform"], {"input_ids": x, "attention_mask": np.ones_like(x)}
        )[0][0]
        yield resample(audio / max(0.01, np.max(np.abs(audio))) * 0.9, 16000)


def spectrum(audio):
    wave = np.pad(audio, (384, 384), mode="reflect")
    frames = np.lib.stride_tricks.sliding_window_view(wave, 1024)[::256]
    stft = np.fft.rfft(frames * np.hanning(1025)[:-1])
    return np.sqrt(abs(stft) ** 2 + 1e-6).astype(np.float32)[None]


class Tone:
    def __init__(self, root):
        # Repeated variable-length embeddings can crash the native DML encoder.
        self.encoder = session(root / "tone_encoder.onnx", allow_gpu=False)
        self.converter = session(root / "tone_converter.onnx")

    def embedding(self, spec):
        return self.encoder.run(None, {self.encoder.get_inputs()[0].name: spec})[0]

    def reference(self, path):
        wave, sr = sf.read(path, frames=22050 * 25, dtype="float32")
        if (
            sr != 22050
            or wave.ndim != 1
            or len(wave) < 22050 * 2
            or np.std(wave) < 0.003
        ):
            raise Problem("Use at least two seconds of clear mono speech at 22,050 Hz.")
        return self.embedding(spectrum(wave))

    def apply(self, wave, target, converter=None):
        spec = spectrum(wave)
        inputs = [
            spec.transpose(0, 2, 1),
            np.array([spec.shape[1]], np.int64),
            self.embedding(spec),
            target,
            np.array([0.3], np.float32),
        ]
        feed = {
            i.name: v for i, v in zip(self.converter.get_inputs(), inputs, strict=True)
        }
        return (converter or self.converter).run(None, feed)[0].reshape(-1)


class Studio:
    def __init__(self, root):
        self.root = root
        self.cache = {}

    def load(self, key):
        if key not in self.cache:
            if not installed(self.root, key):
                raise Problem("Install or repair the required voice in AI models.")
            self.cache[key] = {
                "en": English,
                "bn": Bengali,
                "tone": Tone,
                "swara": Swara,
            }[key](self.root)
        return self.cache[key]

    def render(self, req, path, tick):
        tone = self.load("tone") if req.profile else None
        target = None
        converter = None
        if req.trained:
            from training import adapted

            converter, target = adapted(
                self.root, path.parent / (req.profile + ".safetensors")
            )
        if tone and target is None:
            target = tone.reference(path.parent / (req.profile + ".wav"))
        count = 0
        with sf.SoundFile(
            path, mode="w", format="WAV", channels=1, samplerate=22050, subtype="PCM_16"
        ) as out:

            def write(audio):
                if tone:
                    audio = tone.apply(audio, target, converter)
                if not len(audio) or not np.isfinite(audio).all():
                    raise Problem("Empty or invalid signal.")
                out.write(audio)

            if req.source:
                with sf.SoundFile(path.parent / (req.source + ".wav")) as f:
                    if f.samplerate != 22050 or f.channels != 1:
                        raise Problem("Import the source as mono at 22,050 Hz.")
                    for block in f.blocks(22050 * 12, dtype="float32"):
                        tick(f.tell() * 99 // len(f))
                        if len(block) > 1024:
                            write(block)
            else:
                swara = req.voice in ("swara", "swara_m")
                for lang, text in chunks(req.text, "bn" if swara else req.voice):
                    if lang == "bn" and not swara and not req.noncommercial:
                        raise Problem(
                            "Confirm noncommercial use in AI models for Bengali."
                        )
                    if swara:
                        audio = self.load("swara").render(
                            text, req.speed, int(req.voice == "swara_m")
                        )
                    else:
                        audio = self.load(lang).render(text, req.speed)
                    for wave in audio:
                        tick(min(98, count * 99 // len(req.text)))
                        write(resample(wave, 24000) if swara else wave)
                        out.write(np.zeros(int(22050 * req.pause / 1000), np.float32))
                    count += len(text)
            if out.tell() == 0:
                raise Problem("Enter a sentence or select a longer clip.")
