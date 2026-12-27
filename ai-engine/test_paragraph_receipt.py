"""Receipt and isolation checks without any model inference."""

import hashlib
from pathlib import Path

import numpy as np
import pytest
import soundfile as sf
from pydantic import ValidationError
from server import Job, Order, Worker


def render(order, path, tick):
    sf.write(path, np.linspace(-0.2, 0.2, 4096), 22050, format="WAV", subtype="PCM_16")
    tick(90)


def test_only_original_paragraphs_can_request_receipts():
    opts = {"text": "আজ নদীর তীরে।", "paragraph_receipt": "f" * 32}
    assert Order(**opts).paragraph_receipt == "f" * 32
    for extra in [
        {"action": "install"},
        {"paragraph_receipt": "../bad"},
        {"profile": "c" * 32, "consent": True},
        {"conditioning": "d" * 32, "samples": ["b" * 32], "consent": True},
    ]:
        with pytest.raises(ValidationError):
            Order(**(opts | extra))


def test_proof_exists_before_publication_and_excludes_script(tmp_path, monkeypatch):
    worker = Worker(tmp_path, tmp_path / "models")
    monkeypatch.setattr(worker.studio, "render", render)
    token = "e" * 32
    job = Job(id="a" * 32)
    proof = worker.audio / (token + ".paragraph")
    replace = Path.replace
    observed = []

    def inspect(path, target):
        if path.suffix == ".partial":
            assert not target.exists()
            digest = hashlib.sha256(path.read_bytes()).hexdigest().upper()
            observed.append(proof.read_text(encoding="ascii"))
            assert observed == [f"{token}:{job.id}:{digest}"]
        return replace(path, target)

    with monkeypatch.context() as patch:
        patch.setattr(Path, "replace", inspect)
        worker.run(job, Order(text="Test speech", paragraph_receipt=token))
    assert job.state == "done" and len(observed) == 1
    with pytest.raises(FileExistsError):
        worker.run(Job(id="b" * 32), Order(text="Other speech", paragraph_receipt=token))
    assert proof.read_text(encoding="ascii") == observed[0]
    assert not list(worker.audio.glob("*.partial"))
    worker.run(Job(id="c" * 32), Order(text="No receipt"))
    assert len(list(worker.audio.glob("*.wav"))) == 2
    assert list(worker.audio.glob("*.paragraph")) == [proof]


def test_publish_failure_leaves_no_receipt_or_partial(tmp_path, monkeypatch):
    worker = Worker(tmp_path, tmp_path / "models")
    monkeypatch.setattr(worker.studio, "render", render)

    def fail(*args):
        raise OSError("Publication denied")

    monkeypatch.setattr(Path, "replace", fail)
    with pytest.raises(OSError, match="Publication denied"):
        worker.run(Job(id="a" * 32), Order(text="Test", paragraph_receipt="b" * 32))
    assert not list(worker.audio.iterdir())
