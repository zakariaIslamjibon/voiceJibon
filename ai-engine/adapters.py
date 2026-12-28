import json
import unicodedata
from functools import lru_cache

import numpy as np
import soundfile as sf
from accelerator import Session
from catalog import EN, Problem, installed
from narration import pieces, sentence_pieces
from piper_tts import PiperConfig, PiperVoice, SynthesisConfig
from speech_join import SpeechFragment
from swara import Swara, mixed_reference_text


def session(path, *, allow_gpu=True):
    return Session(path, allow_gpu=allow_gpu)


def chunks(text, voice):
    for language, phrase, _ in pieces(text, voice):
        yield language, phrase


@lru_cache(maxsize=1)
def _swara_filter():
    # 24 kHz to 22.05 kHz repeats every 147 outputs and 160 inputs.
    # Center each filter at the fractional input time to avoid a group delay.
    fractions = (np.arange(147) * 160 % 147)[:, None] / 147
    distance = np.arange(-63, 65)[None, :] - fractions
    weights = np.sinc(distance * 0.875) * np.kaiser(128, 8.6)
    return weights / weights.sum(axis=1, keepdims=True)


def _swara_resample(y):
    output = np.empty((len(y) * 147 + 159) // 160, dtype=np.float32)
    if not len(output):
        return output
    # Convert once, instead of promoting each sample in all 128 overlapping taps.
    samples64 = np.asarray(y, dtype=np.float64)
    windows = np.lib.stride_tricks.sliding_window_view(
        np.pad(samples64, (63, 64), mode="edge"), 128
    )
    # Strided views keep the temporary storage proportional to the clip length.
    for phase, weights in enumerate(_swara_filter()[: len(output)]):
        samples = output[phase::147]
        frames = windows[phase * 160 // 147 :: 160][: len(samples)]
        samples[:] = np.einsum("ij,j->i", frames, weights)
    return output


def resample(y, rate):
    if rate == 24000:
        return _swara_resample(y)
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


def speech_headroom(wave):
    """Keep a full-scale phrase away from the PCM16 rails without boosting quiet audio."""
    peak = np.max(np.abs(wave))
    return wave * (0.98 / peak) if peak > 0.98 else wave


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

    def render(self, req, path, tick, *, conditioning=None):
        tone = self.load("tone") if req.profile or conditioning is not None else None
        target = conditioning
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

            def prepare(audio):
                if tone:
                    audio = tone.apply(audio, target, converter)
                    if conditioning is not None and (
                        not len(audio) or np.std(audio) < 1e-5
                    ):
                        raise Problem("No conditioned signal. Check the voice samples.")
                if not len(audio) or not np.isfinite(audio).all():
                    raise Problem("Empty or invalid signal.")
                return audio

            if req.source:
                with sf.SoundFile(path.parent / (req.source + ".wav")) as f:
                    if f.samplerate != 22050 or f.channels != 1:
                        raise Problem("Import the source as mono at 22,050 Hz.")
                    for block in f.blocks(22050 * 12, dtype="float32"):
                        tick(f.tell() * 99 // len(f))
                        if len(block) > 1024:
                            out.write(prepare(block))
            else:
                if req.voice in ("bilingual", "bilingual_m"):
                    for pack in ("swara", "en"):
                        if pack not in self.cache and not installed(self.root, pack):
                            raise Problem("Install Tiny Swara and Piper in AI models.")
                route = {
                    "swara": "bn",
                    "swara_m": "bn",
                    "swara_mix": "auto",
                    "bilingual": "auto",
                    "bilingual_m": "auto",
                }.get(req.voice, req.voice)
                pending = None
                previous_sentence = None
                previous_end = 0
                gap = np.zeros(22050 * req.pause // 1000, np.float32)
                paragraph_ms = getattr(req, "paragraph_pause", None)
                paragraph = (
                    gap if paragraph_ms is None or paragraph_ms == req.pause
                    else np.zeros(22050 * paragraph_ms // 1000, np.float32)
                )
                for lang, text, end, sentence in sentence_pieces(req.text, route):
                    swara = lang == "bn" and req.voice in (
                        "swara",
                        "swara_m",
                        "swara_mix",
                        "bilingual",
                        "bilingual_m",
                    )
                    if lang == "bn" and not swara and not req.noncommercial:
                        raise Problem(
                            "Confirm noncommercial use in AI models for Bengali."
                        )
                    if swara:
                        spoken = mixed_reference_text(text) if req.voice == "swara_mix" else text
                        audio = self.load("swara").render(
                            spoken, req.speed, int(req.voice in ("swara_m", "bilingual_m")), req.pitch
                        )
                    else:
                        audio = self.load(lang).render(text, req.speed)
                    for wave in audio:
                        tick(min(98, count * 99 // len(req.text)))
                        samples = resample(wave, 24000) if swara else wave
                        # OpenVoice needs the complete source window for its embedding.
                        # Join the converted signal once, before adding explicit pauses.
                        samples = prepare(samples)
                        if req.voice in ("bilingual", "bilingual_m", "swara_mix"):
                            fragment = SpeechFragment(
                                samples, lang, sentence, text, converted=conditioning is not None
                            )
                            if pending is not None:
                                pending.connect(fragment)
                                out.write(speech_headroom(pending.output()))
                            pending = fragment
                        if previous_sentence is not None and sentence != previous_sentence:
                            # Model windows and language fragments share a sentence start.
                            # A line break takes precedence, even after terminal punctuation.
                            newline = paragraph is not gap and (
                                req.text.find("\n", previous_end, end) >= 0
                                or req.text.find("\r", previous_end, end) >= 0
                            )
                            silence = paragraph if newline else gap
                            if len(silence):
                                out.write(silence)
                        if pending is None:
                            out.write(speech_headroom(samples))
                        previous_sentence = sentence
                        previous_end = end
                    count = end
                    tick(count * 99 // len(req.text))
                if pending is not None:
                    out.write(speech_headroom(pending.output()))
            if out.tell() == 0:
                raise Problem("Enter a sentence or select a longer clip.")
