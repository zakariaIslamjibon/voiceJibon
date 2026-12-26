"""Local training progress checks. Acoustic cases generate their own synthetic references."""

import os
import time
from pathlib import Path

import pytest
from fastapi.testclient import TestClient
from server import Job, create
from training import EpochClock


def test_progress_excludes_preparation_and_hides_unstable_or_terminal_times():
    now = 1800
    job = Job(id="a" * 32, state="running")
    assert job.training is None
    clock = job._epoch_clock = EpochClock(8, 10, lambda: now)
    for epoch, duration in enumerate([2, 6, 5, 5], 9):
        clock.begin(epoch)
        assert job.training["seconds"] is None
        now += duration
        clock.completed()
    clock.begin(13)
    assert job.model_dump()["training"] == {
        "phase": "Updating weights", "epoch": 13, "lastEpoch": 18, "seconds": 30
    }
    now += 2.2
    clock.phase("Checking validation audio")
    assert job.training["seconds"] == 28
    now += 6
    clock.phase("Saving checkpoint")
    assert job.training["seconds"] is None
    for state in ("done", "failed", "cancelled", "queued"):
        job.state = state
        assert job.training is None
    job.state = "running"
    job._epoch_clock = EpochClock(12, 6, lambda: now)
    job._epoch_clock.begin(13)
    assert job.training["seconds"] is None


@pytest.mark.skipif(
    os.getenv("VJ_TRAINING_TIMING") != "1" or not os.getenv("VJ_MODELS"),
    reason="Explicit synthetic CPU qualification with local Piper and OpenVoice",
)
@pytest.mark.parametrize("multi", [False, True])
def test_cpu_training_progress(tmp_path, multi):
    with TestClient(
        create(tmp_path, "sample", Path(os.environ["VJ_MODELS"])),
        headers={"Authorization": "Bearer sample"},
    ) as api:
        def run(data, cancel_after=None):
            task = api.post("/v1/jobs", json=data).raise_for_status().json()
            url = "/v1/jobs/" + task["id"]
            frames = {}
            cancelled = False
            start = time.monotonic()
            for _ in range(2400):
                task = api.get(url).raise_for_status().json()
                frame = task["training"]
                if task["state"] not in ("queued", "running"):
                    assert frame is None
                    assert task["state"] == ("cancelled" if cancelled else "done"), task["error"]
                    elapsed = time.monotonic() - start
                    print("cancel" if cancelled else "complete", flush=True)
                    for epoch, (stamp, estimate) in frames.items():
                        print(multi, epoch, estimate, round(elapsed - stamp, 3))
                    return task, frames
                if frame:
                    n = frame["epoch"]
                    frames.setdefault(n, (time.monotonic() - start, frame["seconds"]))
                    if cancel_after and n > cancel_after and not cancelled:
                        api.delete(url).raise_for_status()
                        cancelled = True
                time.sleep(0.05)
            pytest.fail("Bounded local training deadline exceeded")

        texts = [
            "On a winter morning the first train entered the station and the silver bell sounded twice.",
            "The air was warm and clear as our small boat crossed the river on the way to the market.",
            "Please collect the books from the table and set them beside the wooden door before you go outside.",
        ]
        keys = [run({"text": t})[0]["id"] for t in (texts if multi else texts[:1])]
        args = {"action": "train", "profile": keys[0], "consent": True, "rate": 0.0001, "epochs": 8}
        if multi:
            args["dataset"] = keys
        result, frames = run(args, cancel_after=5)
        assert result["state"] == "cancelled" and 5 <= len(result["metrics"]) < 8
        assert all(eta is None for n, (_, eta) in frames.items() if n <= 3)
        offset = result["metrics"][-1]["epoch"]
        resumed, frames = run({**args, "resume": True, "epochs": 10})
        assert resumed["metrics"][-1]["epoch"] == offset + 10
        assert frames and min(frames) > offset
        assert all(eta is None for n, (_, eta) in frames.items() if n <= offset + 3)
