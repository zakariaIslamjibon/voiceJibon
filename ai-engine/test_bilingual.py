"""The bilingual narrator uses two ordinary packs, without MMS or a private profile."""

import os
import time
from pathlib import Path

import numpy as np
import psutil
import pytest
import soundfile as sf
from adapters import resample, speech_headroom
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


def test_swara_rate_preserves_length_level_and_alignment():
    for length in (0, 1, 2, 159, 160, 161, 319, 320, 321, 48000):
        wave = resample(np.full(length, 0.25, dtype=np.float32), 24000)
        assert wave.dtype == np.float32
        assert len(wave) == (length * 147 + 159) // 160
        np.testing.assert_array_equal(wave, 0.25)
    impulse = np.zeros(480, dtype=np.float32)
    impulse[160] = 1
    assert np.argmax(resample(impulse, 24000)) == 147


@pytest.mark.parametrize("frequency", [1000, 5000, 8000, 9500, 11700])
def test_swara_band_and_alias_rejection(frequency):
    def tone(rate):
        return np.sin(2 * np.pi * frequency * np.arange(rate) / rate)

    actual = resample(tone(24000).astype(np.float32), 24000)[256:-256]
    expected = tone(22050)[256:-256] if frequency < 11025 else 0
    np.testing.assert_allclose(actual, expected, atol=0.0005)


def test_headroom_preserves_quiet_samples_and_relative_levels():
    quiet = np.array([0, -0.9, 0.65], dtype=np.float32)
    assert speech_headroom(quiet) is quiet
    loud = np.array([0, -1.2, 0.6, 0.3], dtype=np.float32)
    np.testing.assert_allclose(speech_headroom(loud), [0, -0.98, 0.49, 0.245])
    assert loud.min() < -1


@pytest.mark.parametrize("voice", ["bilingual", "bilingual_m"])
def test_standard_and_conditioned_speech_stay_separate(tmp_path, voice):
    data = {"text": SCRIPT, "voice": voice}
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
def test_mixed_male_keeps_original_speaker_and_gaps(tmp_path):
    root = Path(os.environ["VJ_MODELS"])
    assert installed(root, "en") and installed(root, "swara")
    worker = Worker(tmp_path, root)
    bn = "নদীর ধারে ছোট্ট একটি বাড়ি।"
    en = "Please keep your ticket ready."

    def generate(key, voice, text):
        job = Job(id=key * 32)
        order = Order(voice=voice, text=text, speed=0.95, pause=300, paragraph_pause=650)
        worker.run(job, order)
        samples, rate = sf.read(worker.audio / (job.id + ".wav"), dtype="int16")
        assert rate == 22050 and samples.std() > 30 and order.text == text and job.state == "done"
        return samples

    male = generate("a", "swara_m", bn)
    female = generate("b", "swara", bn)
    mixed = generate("c", "bilingual_m", f"{bn} {en}\r{bn}")
    assert len(male) != len(female)
    assert np.corrcoef(male, mixed[:len(male)])[0, 1] > 0.9
    assert np.corrcoef(male, mixed[-len(male):])[0, 1] > 0.9
    assert not np.any(mixed[len(male):len(male) + 6615])
    assert not np.any(mixed[-len(male) - 14332:-len(male)])
    assert mixed[len(male) + 6615:-len(male) - 14332].std() > 30
    assert set(worker.studio.cache) == {"en", "swara"}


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


@pytest.mark.skipif(
    os.getenv("VJ_LONG_RETRY") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Piper packs",
)
def test_late_cancellation_respects_source_positions(tmp_path, monkeypatch):
    models = Path(os.environ["VJ_MODELS"])
    assert installed(models, "en") and installed(models, "swara")
    worker = Worker(tmp_path, models)
    bn = "সকালের প্রথম আলোয় আমরা নদীর পাড় ধরে হাঁটছিলাম আর জেলেরা ধীরে ধীরে নৌকা নিয়ে বাজারের দিকে যাচ্ছিলেন"
    en = "On the way to the station we crossed the bridge and watched the morning boats pass slowly under the trees"
    script = "\r\n".join([
        ", ".join([bn] * 3) + "।", ", ".join([en] * 3) + ".",
        "আজ বইয়ের দাম ১২৫.৫০ টাকা। Next stop, Sylhet.",
        "সন্ধ্যায় আবার বৃষ্টি হবে। We will be home before dark.",
        "ভোরে পাখি ডাকল। This is the end of the reading.",
    ])
    assert [p[2] for p in pieces(script, "auto")] == [205, 308, 516, 630, 658, 677, 705, 734, 751, 783]
    previous, cancelled, retry = (Job(id=c * 32) for c in "abc")
    worker.run(previous, Order(voice="bilingual", text=SCRIPT))
    original = worker.audio / (previous.id + ".wav")
    saved = original.read_bytes()
    order = Order(voice="bilingual", text=script, pause=125, paragraph_pause=370)
    render = worker.studio.render
    requests = []

    def interrupt(request, path, tick):
        def observe(progress):
            tick(progress)
            if path.stem == cancelled.id and progress >= 70 and not requests:
                requests.append((progress, path.stat().st_size))
                worker.cancel.add(cancelled.id)

        render(request, path, observe)

    monkeypatch.setattr(worker.studio, "render", interrupt)
    with pytest.raises(Cancelled):
        worker.run(cancelled, order)
    assert len(requests) == 1 and 70 <= requests[0][0] < 100 and requests[0][1] > 65536
    assert list(worker.audio.iterdir()) == [original] and original.read_bytes() == saved
    worker.run(retry, order)
    output = worker.audio / (retry.id + ".wav")
    assert retry.state == "done" and retry.progress == 100 and order.text == script
    assert set(worker.audio.iterdir()) == {original, output} and original.read_bytes() == saved
    samples, rate = sf.read(output)
    assert rate == 22050 and samples.ndim == 1 and len(samples) > 30 * rate
    assert np.isfinite(samples).all() and 0.01 < np.max(np.abs(samples)) < 1
    edges = np.diff(np.r_[0, samples == 0, 0])
    gaps = np.flatnonzero(edges < 0) - np.flatnonzero(edges > 0)
    assert (gaps >= 370 * rate // 1000).sum() >= 4
    print("Cancel progress and size", requests[0], "retry frames", len(samples))


@pytest.mark.parametrize("pause,paragraph", [(0, 0), (77, 0), (0, 333), (333, 77), (2000, None)])
@pytest.mark.parametrize("line", ["\n", "\r", "\r\n", " \n\n  \r"])
def test_pause_boundaries_are_exact_even_across_chunks(tmp_path, pause, paragraph, line):
    from adapters import Studio

    class Voice:
        def __init__(self, size):
            self.size = size

        def render(self, *_):
            # Two model chunks per phrase. Swara is resampled from 24 kHz.
            yield np.full(self.size, 0.25, np.float32)
            yield np.full(self.size, -0.25, np.float32)

    studio = Studio(tmp_path)
    studio.cache = {"en": Voice(147), "swara": Voice(160)}
    out = tmp_path / "reading.wav"
    phrase = np.repeat([8192, -8192], 147).tolist()
    sentence = [0] * (pause * 22050 // 1000)
    para = sentence if paragraph is None else [0] * (paragraph * 22050 // 1000)
    for voice, script, first in [
        ("en", f"One. Two.{line}Three.", phrase),
        ("swara", f"এক। দুই{line}তিন।", phrase),
        ("bilingual", f"আজ Hello নদী। Go now.{line}কাল", phrase * 3),
        ("en", "x" * 420 + f"{line}Hi. Bye.", None),
    ]:
        req = Order(voice=voice, text=line + script + line, pause=pause, paragraph_pause=paragraph)
        studio.render(req, out, lambda _: None)
        samples, rate = sf.read(out, dtype="int16")
        assert rate == 22050
        expected = (first + sentence + phrase + para + phrase if first is not None
                    else phrase * 2 + para + phrase + sentence + phrase)
        np.testing.assert_array_equal(samples, expected)


@pytest.mark.skipif(
    os.getenv("VJ_BILINGUAL") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Piper packs",
)
def test_bengali_dialogue_acoustic_pauses(tmp_path):
    from adapters import Studio

    studio = Studio(Path(os.environ["VJ_MODELS"]))
    for index, (text, voice, pause, expected) in enumerate([
        ("আমাদের গ্রামে একটি নদী আছে।আজ আকাশ পরিষ্কার।", "swara", 420, 420),
        ("“আমাদের গ্রামে একটি নদী আছে।” আজ আকাশ পরিষ্কার।", "swara", 420, 420),
        ("তুমি কেমন আছ?আমি ভালো আছি।", "swara", 420, 420),
        ("নদীর ধারে বৃষ্টি হচ্ছে।We will be home soon.", "bilingual", 420, 420),
        ("আজ আকাশ পরিষ্কার।কাল বৃষ্টি হবে।", "swara", 0, 0),
        ("“আজ আকাশ পরিষ্কার।”\r\nকাল বৃষ্টি হবে।", "swara", 420, 650),
    ]):
        request = Order(text=text, voice=voice, pause=pause, paragraph_pause=650)
        path = tmp_path / f"dialogue-{index}.wav"
        studio.render(request, path, lambda _: None)
        samples, rate = sf.read(path)
        assert request.text == text and rate == 22050 and np.isfinite(samples).all()
        edges = np.diff(np.r_[0, samples == 0, 0])
        starts, ends = np.flatnonzero(edges > 0), np.flatnonzero(edges < 0)
        gaps = [(a, b) for a, b in zip(starts, ends) if a and b < len(samples) and b - a > rate // 10]
        print(index, len(samples), [int(b - a) for a, b in gaps])
        if expected:
            (left, right), = gaps
            assert 0 <= right - left - expected * rate // 1000 <= 8
            assert np.std(samples[:left]) > 0.001 and np.std(samples[right:]) > 0.001
        else:
            assert not gaps


def test_paragraph_request_contract():
    assert Order(text="One. Two.").paragraph_pause is None
    for value in (-1, 2001, True, "50", 0.3):
        with pytest.raises(ValidationError):
            Order(text="Reading", paragraph_pause=value)
    with pytest.raises(ValidationError):
        Order(action="unload", voice="en", paragraph_pause=0)
    with pytest.raises(ValidationError):
        Order(source="a"*32, profile="b"*32, consent=True, paragraph_pause=0)


@pytest.mark.skipif(
    os.getenv("VJ_BILINGUAL") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Piper packs",
)
def test_real_pause_frame_budget(tmp_path, monkeypatch):
    import adapters

    studio = adapters.Studio(Path(os.environ["VJ_MODELS"]))
    spoken = []

    def observe(wave):
        samples = speech_headroom(wave)
        spoken.append(len(samples))
        return samples

    monkeypatch.setattr(adapters, "speech_headroom", observe)
    for voice, text in [
        ("swara", "আজ নদী শান্ত। নৌকা চলে।\rআমাদের গ্রামে একটি নদী আছে।"),
        ("en", "The river is calm. A boat sails by.\nThe bridge is open."),
        ("bilingual", "আজ নদী শান্ত। A boat sails by.\r\nআমাদের গ্রামে একটি নদী আছে।"),
    ]:
        for s, p in [(0, 0), (0, 400), (200, 0), (250, 550)]:
            spoken.clear()
            path = tmp_path / "reading.wav"
            order = Order(voice=voice, text=text, pause=s, paragraph_pause=p)
            studio.render(order, path, lambda _: None)
            samples, rate = sf.read(path, dtype="int16")
            gaps = [ms * rate // 1000 for ms in (s, p)]
            print(voice, s, p, spoken, gaps, len(samples))
            assert rate == 22050 and len(spoken) == 3
            assert len(samples) == sum(spoken) + sum(gaps)
            offset = 0
            for length, gap in zip(spoken[:2], gaps, strict=True):
                offset += length
                assert not np.any(samples[offset:offset + gap])
                offset += gap
