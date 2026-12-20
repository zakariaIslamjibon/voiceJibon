"""Local Bengali recognizer checks, including the full authenticated job path."""

import itertools
import os
import time
from pathlib import Path

import numpy as np
import pytest
import soundfile as sf
from adapters import Studio
from catalog import Problem
from fastapi.testclient import TestClient
from recognition import bengali, phrases
from server import create


def test_bengali_boundaries(tmp_path):
    samples = np.zeros(22050 * 29, dtype="float32")
    samples[::311] = 0.25
    path = tmp_path / "long.wav"
    sf.write(path, samples, 22050)
    with sf.SoundFile(path) as file:
        windows = list(phrases(file))
    assert all(len(w) <= 22050 * 12 for _, w in windows)
    np.testing.assert_array_equal(np.concatenate([w for _, w in windows]), samples)
    with pytest.raises(Problem, match="Zipformer"):
        bengali(Studio(tmp_path), path, lambda _: None, lambda: False)


@pytest.mark.skipif(
    os.environ.get("VJ_ROUNDTRIP") != "1" or "VJ_MODELS" not in os.environ,
    reason="Requires permitted noncommercial evaluation",
)
def test_bengali_captions(tmp_path):
    with TestClient(
        create(tmp_path, "test", Path(os.environ["VJ_MODELS"])),
        headers={"Authorization": "Bearer test"},
    ) as api:

        def job(**data):
            task = api.post("/v1/jobs", json=data).raise_for_status().json()
            for _ in range(1200):
                task = api.get("/v1/jobs/" + task["id"]).json()
                if task["state"] not in ("queued", "running"):
                    break
                time.sleep(0.1)
            assert task["state"] == "done", task
            return task

        clip = job(
            voice="bn",
            noncommercial=True,
            text="আমাদের গ্রামের পাশে একটি নদী আছে। প্রতিদিন সকালে আমরা নদীর ধারে হাঁটতে যাই। "
            * 3,
        )
        cues = job(action="transcribe", source=clip["id"], language="bn")["cues"]
        assert len(cues) >= 2
        assert all(a["end"] <= b["start"] for a, b in itertools.pairwise(cues))
        assert all(any("অ" <= c <= "হ" for c in cue["text"]) for cue in cues)
        assert "নদী" in " ".join(cue["text"] for cue in cues)
        job(action="unload", voice="asr_bn")
