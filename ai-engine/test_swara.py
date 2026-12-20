"""The real Swara test uses an isolated directory, never the user's library."""

import io
import os
import shutil
import time
from pathlib import Path

import numpy as np
import pytest
import soundfile as sf
from catalog import MODELS, installed
from fastapi.testclient import TestClient
from server import Order, create


def test_swara_contract():
    for voice in ("swara", "swara_m"):
        assert Order(voice=voice, text="আমি", speed=1.15).voice == voice
    for bad in (
        {"voice": "swara_m", "action": "remove"},
        {"voice": "bn", "action": "install"},
        {"text": "Hello", "voice": "auto", "speed": 1.1},
    ):
        with pytest.raises(ValueError):
            Order(**bad)


@pytest.mark.skipif(
    os.environ.get("VJ_SWARA_TESTS") != "1", reason="Install Tiny Swara and Zipformer"
)
def test_swara_worker(tmp_path):
    models = tmp_path / "models"
    models.mkdir()
    source = Path(os.environ["VJ_MODELS"])
    for pack in ("swara", "asr_bn"):
        assert installed(source, pack)
        for name in MODELS[pack].files:
            shutil.copyfile(source / name, models / name)
    with TestClient(
        create(tmp_path, "test", models), headers={"Authorization": "Bearer test"}
    ) as api:

        def job(**data):
            task = api.post("/v1/jobs", json=data).raise_for_status().json()
            for _ in range(900):
                task = api.get("/v1/jobs/" + task["id"]).raise_for_status().json()
                if task["state"] not in ("queued", "running"):
                    break
                time.sleep(0.02)
            assert task["state"] == "done", task
            return task

        text = "আমাদের গ্রামে একটি নদী আছে।"
        for voice in ("swara", "swara_m"):
            lengths = []
            for speed in (0.8, 1, 1.3):
                task = job(voice=voice, text=text, speed=speed, pause=0)
                wav = api.get("/v1/audio/" + task["id"]).raise_for_status()
                samples, rate = sf.read(io.BytesIO(wav.content))
                assert rate == 22050 and samples.ndim == 1 and np.std(samples) > 0.005
                assert np.isfinite(samples).all() and np.max(np.abs(samples)) < 1
                lengths.append(len(samples))
                if speed == 1:
                    cues = job(action="transcribe", source=task["id"], language="bn")[
                        "cues"
                    ]
                    print(voice, cues)
                    assert "নদী" in " ".join(c["text"] for c in cues)
            print(voice, lengths)
            assert lengths[0] > lengths[1] > lengths[2]
        job(action="unload", voice="swara")
        job(action="remove", voice="swara")
        assert not installed(models, "swara") and installed(models, "asr_bn")
