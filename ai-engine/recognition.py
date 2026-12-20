"""Chunked speech recognition. All timestamps use seconds."""

import numpy as np
import soundfile as sf
from catalog import Problem, installed


def recognize(studio, path, req, tick, aborted):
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
