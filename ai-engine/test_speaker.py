import hashlib
import json
import os
import time
from pathlib import Path

import numpy as np
import pytest
import soundfile as sf
from catalog import Problem
from fastapi.testclient import TestClient
from server import create
from speaker import HeldOutAudio, inspect, publish, read_state
from training import reference_samples, resume_reference


def report(path, weights):
    history = json.loads(path.with_suffix(".history.json").read_bytes())
    return history[hashlib.sha256(weights).hexdigest()]


def test_reference_resume_checks_pcm_and_preserves_legacy(tmp_path):
    path = tmp_path / "recording.wav"
    weights = path.with_suffix(".safetensors")
    samples = np.arange(22050 * 6, dtype=np.int16)
    sf.write(path, samples, 22050)
    _, signature = reference_samples(path)
    state = {"weight": np.zeros((1, 32, 7), np.float32), "epoch": np.array([1])}
    publish(weights, state, [], [])
    assert "reference" not in resume_reference(weights, signature)
    state["reference"] = signature
    publish(weights, state, [], [])
    saved = weights.read_bytes()
    samples[-1] += 1
    sf.write(path, samples, 22050)
    _, changed = reference_samples(path)
    with pytest.raises(Problem, match="original training audio"):
        resume_reference(weights, changed)
    assert weights.read_bytes() == saved
    np.testing.assert_array_equal(resume_reference(weights, signature)["reference"], signature)
    sf.write(path, np.array([np.nan], dtype=np.float32), 22050, subtype="FLOAT")
    with pytest.raises(Problem, match="valid mono"):
        reference_samples(path)
    sf.write(path, samples, 16000)
    with pytest.raises(Problem):
        reference_samples(path)


def test_history_before_and_after_interrupted_publication(tmp_path, monkeypatch):
    path = tmp_path / "test.safetensors"
    previous = path.with_suffix(".previous.safetensors")
    state = {"weight": np.zeros((1, 32, 7), np.float32), "epoch": np.array([1])}
    takes = [str(i) * 32 for i in range(3)]
    metrics = [{"epoch": 1, "loss": 0.2, "validation": 0.3}]
    publish(path, state, metrics, [])
    first = path.read_bytes()
    publish(path, state, metrics, takes)
    second = path.read_bytes()
    assert first != second
    assert all(key.encode() not in second for key in takes)

    def interrupt(*args):
        raise OSError("interrupted")

    with monkeypatch.context() as patch:
        patch.setattr("speaker.shutil.copyfile", interrupt)
        with pytest.raises(OSError, match="interrupted"):
            publish(path, state, metrics, [])
    assert path.read_bytes() == second and previous.read_bytes() == first
    assert report(path, first)["takes"] == []
    assert report(path, second)["takes"] == takes
    assert not list(tmp_path.glob("*.pending"))
    publish(path, state, metrics * 2, [])
    history = path.with_suffix(".history.json")
    assert len(json.loads(history.read_bytes())) == 3
    assert report(path, path.read_bytes())["metrics"] == metrics * 2
    history.write_bytes(b"{")
    before = path.read_bytes()
    with pytest.raises(Problem, match="damaged"):
        publish(path, state, metrics, [])
    assert path.read_bytes() == before and previous.read_bytes() == second


@pytest.mark.parametrize("target", ["current", "previous"])
def test_failed_rotation_keeps_both_epochs_and_retries(tmp_path, monkeypatch, target):
    path = tmp_path / "profile.safetensors"
    previous = path.with_suffix(".previous.safetensors")
    backup = path.with_suffix(".backup-pending")
    state = {"weight": np.zeros((1, 32, 7), np.float32)}

    def save(epoch):
        state["epoch"] = np.array([epoch])
        publish(path, state, [{"epoch": epoch, "loss": 0.2, "validation": 0.3}], [])

    save(1)
    save(2)
    pair = (path.read_bytes(), previous.read_bytes())
    destination = path if target == "current" else previous
    replace = Path.replace

    def reject(source, dest):
        if dest == destination:
            raise PermissionError("Checkpoint in use")
        return replace(source, dest)

    with monkeypatch.context() as patch:
        patch.setattr(Path, "replace", reject)
        with pytest.raises(PermissionError, match="in use"):
            save(3)
    assert (path.read_bytes(), previous.read_bytes()) == pair
    assert not backup.exists() and not path.with_suffix(".pending").exists()
    for file, epoch in [(path, 2), (previous, 1)]:
        assert read_state(file)["epoch"].item() == epoch
        assert report(path, file.read_bytes())["metrics"][0]["epoch"] == epoch
    save(3)
    assert read_state(path)["epoch"].item() == 3
    assert previous.read_bytes() == pair[0]
    assert not backup.exists()


def test_failed_rollback_preserves_staged_epoch_and_report(tmp_path, monkeypatch):
    path = tmp_path / "profile.safetensors"
    previous = path.with_suffix(".previous.safetensors")
    backup = path.with_suffix(".backup-pending")
    state = {"weight": np.zeros((1, 32, 7), np.float32)}
    for epoch in (1, 2):
        state["epoch"] = np.array([epoch])
        publish(path, state, [{"epoch": epoch}], [])
    replace = Path.replace

    def reject(source, dest):
        if source == backup:
            raise PermissionError("Backup locked")
        return replace(source, dest)

    state["epoch"] = np.array([3])
    with monkeypatch.context() as patch:
        patch.setattr(Path, "replace", reject)
        with pytest.raises(Problem, match="rollback failed"):
            publish(path, state, [{"epoch": 3}], [])
    with pytest.raises(Problem, match="needs review"):
        publish(path, state, [{"epoch": 4}], [])
    for file, epoch in [(previous, 1), (backup, 2), (path, 3)]:
        assert read_state(file)["epoch"].item() == epoch
        assert report(path, file.read_bytes())["metrics"][0]["epoch"] == epoch


def test_invalid_active_checkpoint_does_not_replace_good_backup(tmp_path):
    path = tmp_path / "profile.safetensors"
    previous = path.with_suffix(".previous.safetensors")
    state = {"weight": np.zeros((1, 32, 7), np.float32), "epoch": np.array([1])}
    publish(path, state, [{"epoch": 1}], [])
    first = path.read_bytes()
    publish(path, state, [{"epoch": 2}], [])
    path.write_bytes(b"truncated")
    with pytest.raises(Problem, match="Invalid checkpoint"):
        publish(path, state, [{"epoch": 3}], [])
    assert path.read_bytes() == b"truncated"
    assert previous.read_bytes() == first
    assert report(path, first)["metrics"] == [{"epoch": 1}]


def test_validation_audio_diagnostics():
    levels = HeldOutAudio()
    levels.add(np.zeros(100))
    with pytest.raises(Problem, match="quiet"):
        levels.require_usable()
    levels.add(np.array([1.0, -0.999, 0, 0]))
    levels.require_usable()
    assert levels.peak == 1.0
    assert levels.quiet == 1 and levels.windows == 2
    assert levels.near_full_percent == pytest.approx(200 / 104)
    assert "Review audio" in levels.describe()
    for invalid in (np.array([]), np.array([np.nan]), np.array([np.inf])):
        with pytest.raises(Problem, match="invalid"):
            levels.add(invalid)
    good = HeldOutAudio()
    good.add(np.array([0.4, -0.2, 0.1]))
    assert "Review audio" not in good.describe()


def test_bad_corpus(tmp_path):
    y = np.sin(np.arange(22050 * 6) * 0.1).astype("float32") * 0.05
    for key in ("a", "b"):
        sf.write(tmp_path / (key + ".wav"), y, 22050)
    with pytest.raises(Problem, match="duplicates"):
        inspect(tmp_path, ["a", "b"], lambda _: None)
    for bad in [np.ones_like(y), np.zeros_like(y)]:
        sf.write(tmp_path / "c.wav", bad, 22050)
        with pytest.raises(Problem, match="quiet or clipped"):
            inspect(tmp_path, ["c"], lambda _: None)


def test_permissions(tmp_path):
    with TestClient(
        create(tmp_path, "sample"), headers={"Authorization": "Bearer sample"}
    ) as api:
        ids = [str(i) * 32 for i in (1, 2, 3)]
        for permitted, keys in [
            (False, ids),
            (True, ids[:2]),
            (True, ids[::-1]),
            (True, [ids[0]] * 3),
            (True, ids + ["../escape"]),
        ]:
            resp = api.post(
                "/v1/jobs",
                json={
                    "action": "train",
                    "profile": ids[0],
                    "dataset": keys,
                    "consent": permitted,
                },
            )
            assert resp.status_code == 422


@pytest.mark.skipif(
    "VJ_MODELS" not in os.environ, reason="Requires English and OpenVoice packs"
)
def test_multitake(tmp_path):
    with TestClient(
        create(tmp_path, "sample", Path(os.environ["VJ_MODELS"])),
        headers={"Authorization": "Bearer sample"},
    ) as api:

        def run(expect="done", **data):
            task = api.post("/v1/jobs", json=data).raise_for_status().json()
            for _ in range(2400):
                task = api.get("/v1/jobs/" + task["id"]).json()
                if task["state"] not in ("queued", "running"):
                    break
                time.sleep(0.1)
            assert task["state"] == expect, task
            return task

        scripts = [
            "On a winter morning, the first train slowly entered the station and the silver bell sounded twice.",
            "The air was warm and clear as our small boat crossed the river on the way to the market.",
            "Please collect the books from the table and set them beside the wooden door before you go outside.",
        ]
        keys = [run(text=t)["id"] for t in scripts]
        args = {
            "profile": keys[0],
            "dataset": keys,
            "consent": True,
            "epochs": 1,
            "rate": 0.0001,
        }
        assert "validation only" in run(action="inspect", **args)["report"][-1]
        result = run(action="train", **args)
        for label in ("Before training", "Held-out audio"):
            assert any(line.startswith(label) for line in result["report"])
        check = result["metrics"][-1]
        assert 0 < check["peak"] <= 1
        assert 0 <= check["nearFullPercent"] <= 100
        assert 0 <= check["quietWindows"] < check["windows"] <= 8
        if os.environ.get("VJ_CUDA_TESTS") == "1":
            assert result["acceleration"]["training"] == "CUDA"
            import torch

            torch.cuda.synchronize()
            assert torch.cuda.max_memory_allocated() > 0
            print(
                "CUDA peak allocated bytes",
                torch.cuda.max_memory_allocated(),
                flush=True,
            )
        print(result["metrics"], result["report"], flush=True)
        path = tmp_path / "audio" / (keys[0] + ".safetensors")
        initial = read_state(path)
        assert initial["epoch"].item() == 1
        assert initial["speaker"].shape == (1, 256, 1)
        before = path.read_bytes()
        args["resume"] = True
        changed = {**args, "dataset": [keys[0], keys[2], keys[1]]}
        assert "Resume requires" in run("failed", action="train", **changed)["error"]
        assert path.read_bytes() == before
        resumed = run(action="train", **args)
        assert resumed["metrics"][-1]["windows"] == check["windows"]
        print(resumed["metrics"], resumed["report"], flush=True)
        final = read_state(path)
        assert (
            final["epoch"].item() == 2
            and path.with_suffix(".previous.safetensors").read_bytes() == before
        )
        for key in ("first", "second", "weight"):
            assert not np.array_equal(initial[key], final[key])
        saved = path.read_bytes()
        assert report(path, before) == {"metrics": result["metrics"], "takes": keys}
        assert report(path, saved) == {"metrics": resumed["metrics"], "takes": keys}
        running = api.post("/v1/jobs", json={"action": "train", **args}).json()
        endpoint = "/v1/jobs/" + running["id"]
        for _ in range(900):
            if api.get(endpoint).json()["progress"] >= 5:
                break
            time.sleep(0.05)
        api.delete(endpoint).raise_for_status()
        for _ in range(900):
            if api.get(endpoint).json()["state"] == "cancelled":
                break
            time.sleep(0.05)
        assert api.get(endpoint).json()["state"] == "cancelled"
        assert path.read_bytes() == saved
        result = run(
            text="She can hear the bells ringing in the distance.",
            profile=keys[0],
            consent=True,
            trained=True,
        )
        signal, sr = sf.read(tmp_path / "audio" / (result["id"] + ".wav"))
        assert (
            sr == 22050
            and len(signal) > sr
            and np.isfinite(signal).all()
            and np.std(signal) > 0.002
        )
