"""The bilingual narrator uses two ordinary packs, without MMS or a private profile."""

import os
import time
from pathlib import Path

import numpy as np
import psutil
import pytest
import soundfile as sf
from adapters import speech_headroom
from catalog import Problem, installed
from narration import pieces
from pydantic import ValidationError
from server import Cancelled, Job, Order, Worker

SCRIPT = "আজকের project update Windows 11-এ save করেছি।"


def test_adjacent_scripts_and_original_positions():
    segments = list(pieces(SCRIPT, "auto"))
    assert [s[:2] for s in segments] == [
        ("bn", "আজকের"),
        ("en", "project update Windows 11"),
        ("bn", "এ"),
        ("en", "save"),
        ("bn", "করেছি।"),
    ]
    assert SCRIPT[: segments[1][2]].endswith("11")
    assert segments[-1][2] == len(SCRIPT)
    assert [s[:2] for s in pieces("ঢাকাWindows projectটি", "auto")] == [
        ("bn", "ঢাকা"),
        ("en", "Windows project"),
        ("bn", "টি"),
    ]


def test_headroom_preserves_quiet_samples_and_relative_levels():
    quiet = np.array([0, -0.9, 0.65], dtype=np.float32)
    assert speech_headroom(quiet) is quiet
    loud = np.array([0, -1.2, 0.6, 0.3], dtype=np.float32)
    np.testing.assert_allclose(speech_headroom(loud), [0, -0.98, 0.49, 0.245])
    assert loud.min() < -1


def test_standard_and_conditioned_speech_stay_separate(tmp_path):
    data = {"text": SCRIPT, "voice": "bilingual"}
    good = Order(**data)
    for change in [
        {"text": "  "},
        {"voice": "swara_mix"},
        {"profile": "a" * 32, "consent": True},
        {"conditioning": "a" * 32, "samples": ["b" * 32], "consent": True},
        {"action": "install"},
        {"action": "remove"},
        {"action": "unload"},
    ]:
        with pytest.raises(ValidationError):
            Order(**(data | change))
    worker = Worker(tmp_path, tmp_path / "models")
    with pytest.raises(Problem, match="Tiny Swara and Piper"):
        worker.run(Job(id="1" * 32), good)
    assert not list(worker.audio.iterdir())


@pytest.mark.skipif(
    os.getenv("VJ_BILINGUAL") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Piper packs",
)
def test_local_narration_and_retry(tmp_path):
    root = Path(os.environ["VJ_MODELS"])
    assert installed(root, "en") and installed(root, "swara")
    worker = Worker(tmp_path, root)
    process = psutil.Process()
    source = "বাংলাদেশের আটটি বিভাগের মানুষের কথার ধরনে বৈচিত্র্য আছে। "
    order = Order(voice="bilingual", text=(source + SCRIPT + " ") * 5)
    cancelled = Job(id="a" * 32)
    worker.cancel.add(cancelled.id)
    with pytest.raises(Cancelled):
        worker.run(cancelled, order)
    assert not list(worker.audio.iterdir())
    pair = "আমি এসেছি। আমি যাচ্ছি।"
    cases = [(order.text, 180, 9), (SCRIPT, 180, 0), (pair, 350, 1), (pair, 0, 0)]
    for i, (text, pause, gaps) in enumerate(cases):
        job = Job(id=str(i) * 32)
        start = time.monotonic()
        worker.run(job, Order(voice="bilingual", text=text, pause=pause))
        elapsed = time.monotonic() - start
        assert job.state == "done" and job.progress == 100
        assert set(worker.studio.cache) == {"en", "swara"}
        wave, rate = sf.read(worker.audio / (job.id + ".wav"))
        rms = np.sqrt(np.mean(wave**2))
        clip = (abs(wave) >= 32767 / 32768).sum()
        print(
            len(text), elapsed, process.memory_info().rss, len(wave) / rate, rms, clip
        )
        assert rate == 22050 and wave.ndim == 1
        assert len(wave) > rate * (20 if i == 0 else 1)
        assert np.isfinite(wave).all() and rms > 0.001 and clip == 0
        # Ten sentences need nine inter-sentence gaps. The one mixed sentence
        # has five language fragments but should have no inserted gap.
        edges = np.diff(np.r_[0, wave == 0, 0])
        spans = np.flatnonzero(edges < 0) - np.flatnonzero(edges > 0)
        frames = int(rate * (pause or 150) / 1000)
        assert (spans >= frames).sum() == gaps
        assert wave[-frames:].any()


@pytest.mark.skipif(
    os.getenv("VJ_LONG_RETRY") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Piper packs and a long retry run",
)
def test_late_failure_preserves_previous_take_and_retries(tmp_path, monkeypatch):
    models = Path(os.environ["VJ_MODELS"])
    assert installed(models, "en") and installed(models, "swara")
    worker = Worker(tmp_path, models)
    sentence = "বাংলাদেশের আটটি বিভাগের মানুষের কথার ধরনে বৈচিত্র্য আছে। " + SCRIPT
    initial = Job(id="a" * 32)
    worker.run(initial, Order(voice="bilingual", text=sentence))
    original = worker.audio / (initial.id + ".wav")
    previous = original.read_bytes()
    source = "\r\r".join([sentence] * 44)
    order = Order(voice="bilingual", text=source)
    render = worker.studio.render
    process = psutil.Process()
    memory = []
    failed = Job(id="b" * 32)

    def observed_render(request, path, tick):
        def observe(progress):
            tick(progress)
            memory.append(process.memory_info().rss)
            if path.stem == failed.id and progress >= 85:
                size = path.stat().st_size
                assert size > 100_000
                print("Injected failure at", progress, "percent after", size, "bytes")
                raise OSError("Synthetic late write failure")

        render(request, path, observe)

    monkeypatch.setattr(worker.studio, "render", observed_render)
    with pytest.raises(OSError, match="Synthetic late write failure"):
        worker.run(failed, order)
    assert list(worker.audio.iterdir()) == [original]
    assert original.read_bytes() == previous

    retry = Job(id="c" * 32)
    start = time.monotonic()
    worker.run(retry, order)
    seconds = time.monotonic() - start
    assert retry.state == "done" and retry.progress == 100
    assert original.read_bytes() == previous and order.text == source
    output = worker.audio / (retry.id + ".wav")
    assert set(worker.audio.iterdir()) == {original, output}
    info = sf.info(output)
    assert info.samplerate == 22050 and info.channels == 1 and info.duration > 300
    energy, frames = 0.0, 0
    for block in sf.blocks(output, blocksize=65536):
        assert np.isfinite(block).all() and np.max(np.abs(block)) < 32767 / 32768
        frames += len(block)
        energy += np.sum(block**2)
    rms = np.sqrt(energy / frames)
    assert frames == info.frames and rms > 0.001
    print(len(source), seconds, max(memory), frames, info.duration, rms)
