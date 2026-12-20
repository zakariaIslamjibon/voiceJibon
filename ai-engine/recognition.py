"""Chunked speech recognition. All timestamps use seconds."""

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
        for start, wave in phrases(audio):
            tick(int(start * audio.samplerate * 99 / len(audio)))
            if aborted():
                raise Problem("Transcription cancelled.")
            if len(wave) < 2205 or np.max(np.abs(wave)) < 0.001:
                continue
            stream = model.create_stream()
            stream.accept_waveform(audio.samplerate, wave)
            model.decode_stream(stream)
            tick(audio.tell() * 99 // len(audio))
            text = stream.result.text.strip()
            if text:
                times = stream.result.timestamps
                first = start + max(0, times[0] - 0.12) if times else start
                last = audio.tell() / audio.samplerate
                if first < last:
                    cues.append({"start": first, "end": last, "text": text})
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
