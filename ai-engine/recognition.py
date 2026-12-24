"""Chunked speech recognition. All timestamps use seconds."""

import math
import re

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


def bengali(studio, path, tick, aborted):
    import sherpa_onnx

    root = studio.root
    if "asr_bn" not in studio.cache:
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
            max_active_paths=4,
        )
    model = studio.cache["asr_bn"]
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
                stream = model.create_stream()
                stream.accept_waveform(rate, wave)
                model.decode_stream(stream)
                end = base + offset + len(wave)
                tick(end * 99 // len(audio))
                result = stream.result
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
        return bengali(studio, path, tick, aborted)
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
                language=req.language,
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
