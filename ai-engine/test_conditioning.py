"""Isolated private worker tests with no pack or speech material."""

import os
import uuid
from pathlib import Path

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


def test_mixed_reference_delay_keeps_word_and_sentence_boundaries():
    from narration import sentence_pieces
    from swara import mixed_reference_text

    script = "The train একটু দেরিতে ছাড়বে।"
    first, second = list(sentence_pieces(script, "auto"))
    assert first[:2] == ("en", "The train")
    assert second[0] == "bn" and second[2] == len(script)
    assert mixed_reference_text(second[1]) == "এক্টু দেরিতে ছাড়বে।"
    assert script.endswith(second[1])
    for text in ("একটু পরে আসুন।", "একটু দেরি হবে।", "আজ একটু দেরিতে আসবেন।",
                 "একটু দেরিতেই আসবেন।", "একটুদেরিতে", "একটু দেরিতে"):
        assert mixed_reference_text(text) == text


def test_mixed_private_missing_reference_and_cancel_after_conversion(tmp_path, monkeypatch):
    worker = Worker(tmp_path, tmp_path / "models")
    job = Job(id=key())
    order = Order(text="আজ meeting হবে।", voice="swara_mix", samples=[key(), key()],
                  consent=True, conditioning=key())
    stage = tmp_path / "voice-staging" / order.conditioning
    stage.mkdir(parents=True)
    (stage / "active").touch()
    tone = np.sin(np.arange(44100) / 15).astype(np.float32) * 0.1
    sf.write(stage / (order.samples[0] + ".wav"), tone, 22050)
    converted = []

    class Packs:
        def reference(self, path):
            return np.ones(256)

        def render(self, *args):
            yield tone

        def apply(self, samples, target, converter):
            converted.append(samples)
            if len(converted) == 2:
                worker.cancel.add(job.id)
            return samples

    monkeypatch.setattr(worker.studio, "load", lambda _: Packs())
    with pytest.raises(Problem, match="missing"):
        worker.run(job, order)
    assert not converted and not (stage / "normalized.wav").exists()
    sf.write(stage / (order.samples[1] + ".wav"), -tone, 22050)
    with pytest.raises(Cancelled):
        worker.run(job, order)
    assert len(converted) == 2 and not (stage / "normalized.wav").exists()
    assert not any(worker.audio.iterdir()) and not worker.studio.cache


@pytest.mark.skipif(
    os.getenv("VJ_BILINGUAL") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara, Piper and OpenVoice packs",
)
def test_installed_private_mixed_switches(tmp_path, monkeypatch):
    from adapters import Tone
    from speech_join import SpeechFragment

    worker = Worker(tmp_path, Path(os.environ["VJ_MODELS"]))
    order = Order(
        text="আজকের meeting একটু দেরিতে শুরু হবে। চায়ের দাম BDT ২৫.৫০।\nTake your time.",
        voice="swara_mix", samples=[key(), key()], consent=True, conditioning=key(),
        pause=240, paragraph_pause=510,
    )
    stage = tmp_path / "voice-staging" / order.conditioning
    stage.mkdir(parents=True)
    (stage / "active").touch()
    for sample, text in zip(order.samples, [
        "বাড়ি ফেরার পথে একটা চায়ের দোকান দেখলাম।",
        "দোকানের সামনে বসে বৃষ্টি দেখতে খুব ভালো লাগে।",
    ], strict=True):
        worker.studio.render(
            Order(text=text, voice="swara_m"), stage / (sample + ".wav"), lambda _: None
        )
    references, signals, windows = [], [], []
    from swara import Swara

    inputs = []
    render = Swara.render

    def observe_input(self, text, *args):
        inputs.append(text)
        return render(self, text, *args)

    monkeypatch.setattr(Swara, "render", observe_input)
    reference, apply, output = Tone.reference, Tone.apply, SpeechFragment.output

    def encode(self, path):
        value = reference(self, path)
        references.append(value.copy())
        return value

    def convert(self, samples, target, converter):
        assert len(references) == 2 and converter is None
        np.testing.assert_array_equal(target, np.mean(references, axis=0, dtype=np.float32))
        result = apply(self, samples, target)
        signals.append(result)
        return result

    def inspect(fragment):
        assert fragment.converted and fragment.samples is signals[len(windows)]
        result = output(fragment)
        assert len(result) and np.std(result) > 0.001
        windows.append((fragment.language, fragment.left, fragment.right, len(result)))
        return result

    monkeypatch.setattr(Tone, "reference", encode)
    monkeypatch.setattr(Tone, "apply", convert)
    monkeypatch.setattr(SpeechFragment, "output", inspect)
    job = Job(id=key())
    worker.run(job, order)
    assert job.state == "done" and not worker.studio.cache
    assert inputs[1] == "এক্টু দেরিতে শুরু হবে।"
    assert "meeting একটু দেরিতে" in order.text
    assert not any(worker.audio.iterdir())
    assert [w[:3] for w in windows] == [
        ("bn", False, True), ("en", True, True), ("bn", True, False),
        ("bn", False, False), ("en", False, False),
    ]
    samples, rate = sf.read(stage / "normalized.wav", dtype="int16")
    assert rate == 22050 and len(signals) == len(windows)
    assert sum(w[-1] for w in windows) < sum(map(len, signals))
    offset = 0
    for window, pause in zip(windows, [0, 0, 5292, 11245, 0], strict=True):
        offset += window[-1]
        assert not samples[offset:offset + pause].any()
        offset += pause
    assert offset == len(samples)
    with pytest.raises(Problem, match="already used"):
        worker.run(Job(id=key()), order)
