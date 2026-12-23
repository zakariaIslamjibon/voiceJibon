"""Single-use reference conditioning. Only private staging receives the result."""

import gc
import hashlib
from pathlib import Path

import numpy as np
import soundfile as sf

from catalog import Problem


def openvoice_target(studio, folder, samples, tick):
    tone = studio.load("tone")
    vectors = []
    seen = set()
    for sample in samples:
        tick(0)
        path = folder / (sample + ".wav")
        if not path.is_file() or path.resolve().parent != folder:
            raise Problem("A private sample is missing. Check the dataset and retry.")
        with sf.SoundFile(path) as stream:
            if (
                stream.channels != 1
                or stream.samplerate != 22050
                or stream.subtype != "PCM_16"
                or not 44100 <= len(stream) <= 551250
            ):
                raise Problem("Use 2 to 25 seconds per sample at 22,050 Hz mono.")
            digest = hashlib.sha256(stream.buffer_read(-1, dtype="int16")).digest()
        if digest in seen:
            raise Problem("Remove the duplicate sample.")
        seen.add(digest)
        vectors.append(tone.reference(path))
    if not vectors:
        raise Problem("Choose a voice sample.")
    target = np.mean(vectors, axis=0, dtype=np.float32)
    if not np.isfinite(target).all():
        raise Problem("Unusable sample. Replace the audio.")
    return target


def render_private(studio, root: Path, order, tick, encoder=openvoice_target):
    folder = root.resolve() / "voice-staging" / order.conditioning
    if folder.resolve() != folder or not (folder / "active").is_file():
        raise Problem("Private session closed. Review permission and retry.")
    output = folder / "normalized.wav"
    if output.exists() or output.is_symlink():
        raise Problem("Preview already used. Request a new preview.")
    try:
        # Drop unrelated models before the combined render on small PCs.
        studio.cache.clear()
        target = encoder(studio, folder, order.samples, tick)
        tick(0)
        studio.render(order, output, tick, conditioning=target)
        tick(99)
    except Exception:
        output.unlink(missing_ok=True)
        raise
    finally:
        studio.cache.clear()
        gc.collect()
