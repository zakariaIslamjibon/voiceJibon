"""Render the fixed listening samples for an existing local Core Voice build."""

import argparse
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import numpy as np
import soundfile as sf

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "ai-engine"))
from adapters import Studio
from catalog import installed
from server import Order

BN = "নদীর ধারে ছোট্ট একটি বাড়ি। আজ আমরা সেখানে যাব।"
EN = "A small house stands by the river. We will go there today."
MIXED = "নদীর ধারে ছোট্ট একটি বাড়ি। We will go there today."
SAMPLES = {"swara": BN, "swara_m": BN, "en": EN, "bilingual": MIXED, "bilingual_m": MIXED}


def render(directory):
    packs = directory / "core-packs"
    if not installed(packs, "en") or not installed(packs, "swara"):
        raise ValueError("Install both original voice packs first.")
    destination = directory / "voice-samples"
    if destination.exists():
        raise FileExistsError(destination)
    studio = Studio(packs)
    with TemporaryDirectory(dir=directory) as folder:
        for voice, script in SAMPLES.items():
            path = Path(folder) / (voice + ".wav")
            studio.render(Order(text=script, voice=voice, pause=240), path, lambda _: None)
            data, rate = sf.read(path)
            if (rate != 22050 or data.ndim != 1 or not rate < len(data) < 20 * rate
                    or not np.isfinite(data).all() or data.std() < 0.005 or abs(data).max() >= 1):
                raise ValueError("Unusable voice sample for " + voice)
            print(voice, len(data), flush=True)
        destination.mkdir()
        for voice in SAMPLES:
            source = Path(folder) / (voice + ".wav")
            source.rename(destination / source.name)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("directory", type=Path)
    destination = parser.parse_args().directory.resolve()
    if not destination.is_relative_to(Path(".local").resolve()):
        parser.error("Use an isolated local build.")
    render(destination)
