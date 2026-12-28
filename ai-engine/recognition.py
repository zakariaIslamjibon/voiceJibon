"""Chunked speech recognition. All timestamps use seconds."""

import math
import re
import unicodedata
from collections import Counter

import numpy as np
import soundfile as sf
from catalog import Problem, installed


def phrases(audio):
    """Prefer a quiet boundary in the last four seconds of a 12-second window."""
    sr = audio.samplerate
    while audio.tell() < len(audio):
        start = audio.tell()
        wave = audio.read(sr * 12, dtype="float32")
        if audio.tell() < len(audio):
            frames = wave[sr * 8 :].reshape(-1, sr // 50)
            power = np.mean(frames**2, axis=1)
            edge = int(np.argmin(np.convolve(power, np.ones(8), "valid"))) + 4
            cut = sr * 8 + edge * (sr // 50)
            audio.seek(start + cut)
            wave = wave[:cut]
        yield start / sr, wave


def speech_regions(wave, rate):
    """Separate sustained near-silence while keeping context around each phrase."""
    frame = rate // 50
    peaks = np.maximum.reduceat(np.abs(wave), np.arange(0, len(wave), frame))
    active = np.flatnonzero(peaks >= 0.001)
    if not active.size:
        return
    # Only cut at 800 ms of quiet. Preserve shorter pauses and leave 200 ms
    # on both sides of each cut for the acoustic model.
    gap = 40
    pad = 10
    groups = np.split(active, np.flatnonzero(np.diff(active) > gap) + 1)
    for group in groups:
        left, right = int(group[0]), int(group[-1]) + 1
        first = 0 if left < gap else (left - pad) * frame
        last = (
            len(wave)
            if len(wave) - right * frame < gap * frame
            else (right + pad) * frame
        )
        yield first, wave[first:last]


def word_starts(text, tokens, times, origin, limit):
    """Keep observed starts only when token boundaries match the exact words."""
    if not tokens or len(tokens) != len(times):
        return None
    words, starts = [], []
    separated = True
    previous = -1.0
    for token, time in zip(tokens, times, strict=True):
        if not math.isfinite(time) or time < 0 or time < previous or origin + time >= limit:
            return None
        previous = time
        pieces = re.findall(r"\s+|\S+", token.replace("▁", " "))
        if sum(not p.isspace() for p in pieces) > 1:
            return None  # A token cannot locate two words independently.
        for part in pieces:
            if part.isspace():
                separated = True
            elif separated:
                location = round(origin + time, 3)
                if (starts and location <= starts[-1]) or location >= round(limit, 3):
                    return None
                starts.append(location)
                words.append(part)
                separated = False
            else:
                words[-1] += part
    return starts if starts and words == text.split() else None


def hint_tokens(path, terms):
    """Encode whole words with the installed Zipformer vocabulary, never raw decoder syntax."""
    tokens = {line.rsplit(" ", 1)[0] for line in path.read_text(encoding="utf8").splitlines() if line}
    result = {}
    for word in terms:
        pending = "▁" + word
        # Prefer the longest token with an encodable suffix.
        suffix = {len(pending): []}
        for i in reversed(range(len(pending))):
            for j in range(len(pending), i, -1):
                if j in suffix and pending[i:j] in tokens:
                    suffix[i] = [pending[i:j], *suffix[j]]
                    break
        if 0 not in suffix:
            raise Problem("The Bengali model cannot encode one of the hints. Try a different spelling.")
        result[word] = " ".join(suffix[0])
    return result


def decode_region(model, rate, wave, hints, aborted):
    def decode(prompt=""):
        stream = model.create_stream(hotwords=prompt) if prompt else model.create_stream()
        stream.accept_waveform(rate, wave)
        model.decode_stream(stream)
        return stream.result

    first = decode()
    if not hints or not first.text.strip():
        return first

    def words(result):
        return re.findall(r"[\u0980-\u09ff]+", unicodedata.normalize("NFC", result.text))

    def matches(tokens):
        return Counter(word for word in tokens if word in hints)

    original = words(first)
    found = matches(original)

    missing = "/".join(tokens for word, tokens in hints.items() if word not in found)
    if not missing:
        return first
    if aborted():
        raise Problem("Transcription cancelled.")
    second = decode(missing)
    # Keep timing and text from the same decoder pass. Require a new match
    # without losing any earlier one. Never substitute words in the transcript.
    return second if matches(words(second)) > found else first


def bengali(studio, path, tick, aborted, terms=()):
    import sherpa_onnx

    root = studio.root
    paths = 10 if terms else 4
    cached = studio.cache.get("asr_bn")
    if cached is None or getattr(getattr(cached, "config", None), "max_active_paths", 4) != paths:
        if not installed(root, "asr_bn"):
            raise Problem("Install Bangla Zipformer in AI models for Bengali captions.")
        studio.cache["asr_bn"] = sherpa_onnx.OfflineRecognizer.from_transducer(
            encoder=str(root / "bn_encoder.onnx"),
            decoder=str(root / "bn_decoder.onnx"),
            joiner=str(root / "bn_joiner.onnx"),
            tokens=str(root / "bn_tokens.txt"),
            num_threads=4,
            sample_rate=16000,
            feature_dim=80,
            decoding_method="modified_beam_search",
            max_active_paths=paths,
            hotwords_score=4.0,
        )
    model = studio.cache["asr_bn"]
    hints = hint_tokens(root / "bn_tokens.txt", terms) if terms else {}
    cues = []
    with sf.SoundFile(path) as audio:
        if audio.channels != 1 or audio.samplerate != 22050:
            raise Problem("Import an audio source first.")
        rate = audio.samplerate
        for _, chunk in phrases(audio):
            base = audio.tell() - len(chunk)
            tick(base * 99 // len(audio))
            if aborted():
                raise Problem("Transcription cancelled.")
            if len(chunk) < 2205:
                continue
            for offset, wave in speech_regions(chunk, rate):
                if aborted():
                    raise Problem("Transcription cancelled.")
                result = decode_region(model, rate, wave, hints, aborted)
                end = base + offset + len(wave)
                tick(end * 99 // len(audio))
                text = result.text.strip()
                if text:
                    times = result.timestamps
                    start = (base + offset) / rate
                    first = start + max(0, times[0] - 0.12) if times else start
                    last = end / rate
                    if first < last:
                        cue = {"start": first, "end": last, "text": text}
                        starts = word_starts(
                            text, getattr(result, "tokens", None), times, start, last
                        )
                        if starts:
                            cue["wordStarts"] = starts
                        cues.append(cue)
            tick(audio.tell() * 99 // len(audio))
    if not cues:
        raise Problem("No Bengali speech detected. Try a clearer recording.")
    return cues


def recognize(studio, path, req, tick, aborted):
    if req.language == "bn" and not req.translate:
        return bengali(studio, path, tick, aborted, getattr(req, "bengali_hints", ()))
    from pywhispercpp.model import Model

    if "asr" not in studio.cache:
        if not installed(studio.root, "asr"):
            raise Problem("Install Whisper from AI models.")
        studio.cache["asr"] = Model(
            str(studio.root / "ggml-tiny-q5_1.bin"),
            n_threads=4,
            print_progress=False,
            print_realtime=False,
        )
    model = studio.cache["asr"]
    cues = []
    with sf.SoundFile(path) as audio:
        if audio.channels != 1 or audio.samplerate != 22050:
            raise Problem("Import an audio source first.")
        while audio.tell() < len(audio):
            start = audio.tell()
            tick(start * 99 // len(audio))
            wave = audio.read(22050 * 60, dtype="float32")
            x = np.arange(len(wave))
            data = np.interp(np.arange(0, len(wave), 22050 / 16000), x, wave).astype(
                "float32"
            )
            for s in model.transcribe(
                data,
                # pywhispercpp persists options on a cached decoder. The empty
                # language requests detection without looking up a code "auto".
                language="" if req.language == "auto" else req.language,
                detect_language=False,
                translate=req.translate,
                abort_callback=aborted,
                no_context=True,
            ):
                a = start / 22050 + s.t0 / 100
                b = min(audio.tell() / 22050, start / 22050 + s.t1 / 100)
                if s.text.strip() and b > a:
                    cues.append({"start": a, "end": b, "text": s.text.strip()})
            tick(audio.tell() * 99 // len(audio))
    if not cues:
        raise Problem(
            "No speech detected. Try a clearer source or specify its language."
        )
    return cues
