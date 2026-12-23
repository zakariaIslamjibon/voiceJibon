"""Isolated private worker tests with no pack or speech material."""

import uuid

import numpy as np
import pytest
import soundfile as sf
from catalog import Problem
from pydantic import ValidationError
from server import Cancelled, Job, Order, Worker


def key():
    return uuid.uuid4().hex


def test_private_order_scope():
    payload = {
        "text": "বাংলা",
        "voice": "swara_mix",
        "samples": [key()],
        "conditioning": key(),
        "consent": True,
    }
    Order(**payload)
    repeated = key()
    for change in [
        {"consent": False},
        {"samples": []},
        {"samples": [repeated, repeated]},
        {"conditioning": "../"},
        {"source": key()},
        {"profile": key()},
        {"trained": True},
        {"action": "train"},
        {"action": "inspect"},
        {"samples": [key() for _ in range(7)]},
    ]:
        with pytest.raises(ValidationError):
            Order(**(payload | change))


def test_private_worker_failure_and_cancellation(tmp_path, monkeypatch):
    worker = Worker(tmp_path, tmp_path / "models")
    job = Job(id=key())
    order = Order(text="Test", samples=[key()], consent=True, conditioning=key())
    with pytest.raises(Problem):
        worker.run(job, order)
    stage = tmp_path / "voice-staging" / order.conditioning
    stage.mkdir(parents=True)
    (stage / "active").touch()
    sf.write(stage / (order.samples[0] + ".wav"), np.zeros(44100), 22050)
    with pytest.raises(Problem):
        worker.run(job, order)
    worker.cancel.add(job.id)
    with pytest.raises(Cancelled):
        worker.run(job, order)
    worker.cancel.clear()

    class Encoder:
        def reference(self, path):
            return np.ones(256)

    monkeypatch.setattr(worker.studio, "load", lambda key: Encoder())

    def interrupt(req, output, tick, **kwargs):
        output.write_bytes(b"incomplete")
        worker.cancel.add(job.id)
        tick(50)

    monkeypatch.setattr(worker.studio, "render", interrupt)
    with pytest.raises(Cancelled):
        worker.run(job, order)
    assert not (stage / "normalized.wav").exists()
    assert not any(worker.audio.iterdir())
    assert not worker.studio.cache
