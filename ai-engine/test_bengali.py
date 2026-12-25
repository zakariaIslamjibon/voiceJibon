"""Local Bengali recognizer checks, including the full authenticated job path."""

import itertools
import os
import time
import unicodedata
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import pytest
import soundfile as sf
from adapters import Studio
from catalog import Problem
from fastapi.testclient import TestClient
from pydantic import ValidationError
from recognition import (
    bengali,
    decode_region,
    hint_tokens,
    phrases,
    recognize,
    speech_regions,
    word_starts,
)
from server import Order, create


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


def test_short_quiet_tail_and_last_partial_frame():
    rate = 22050
    quiet = rate * 4 // 5
    wave = np.zeros(rate + quiet, dtype="float32")
    wave[:rate] = 0.25
    (short,) = speech_regions(wave[:-1], rate)
    assert short[0] == 0 and len(short[1]) == len(wave) - 1
    (trimmed,) = speech_regions(wave, rate)
    assert trimmed[0] == 0 and len(trimmed[1]) == rate + rate // 5
    wave[-2] = 0.25
    (partial,) = speech_regions(wave[:-1], rate)
    np.testing.assert_array_equal(partial[1], wave[:-1])


def test_pause_boundaries_keep_absolute_bengali_times(tmp_path):
    """Test scheduling only, with no claims about recognition accuracy."""
    rate = 22050
    path = tmp_path / "pauses.wav"
    wave = np.zeros(16 * rate, dtype="float32")
    wave[rate : 2 * rate] = 0.25
    wave[4 * rate : 6 * rate] = 0.25
    wave[5 * rate : 5 * rate + rate // 2] = 0
    wave[12 * rate : 13 * rate] = 0.25
    wave[15 * rate :] = 0.25
    sf.write(path, wave, rate)
    inputs = []
    progress = []

    def stream():
        return SimpleNamespace(
            accept_waveform=lambda _, data: inputs.append(data.copy()),
            result=SimpleNamespace(text=" কথা ", timestamps=[0.08]),
        )

    studio = Studio(tmp_path)
    studio.cache["asr_bn"] = SimpleNamespace(
        create_stream=stream, decode_stream=lambda _: None
    )
    cues = bengali(studio, path, progress.append, lambda: False)
    assert len(cues) == 4
    for cue, (a, b) in zip(cues, [(0.8, 2.2), (3.8, 6.2), (11.8, 13.2), (14.8, 16)]):
        assert cue["start"] == pytest.approx(a)
        assert cue["end"] == pytest.approx(b)
        assert cue["text"] == "কথা"
    assert sum(np.count_nonzero(data) for data in inputs) == np.count_nonzero(wave)
    assert progress == sorted(progress) and progress[-1] == 99

    inputs.clear()
    with pytest.raises(Problem, match="cancelled"):
        bengali(studio, path, progress.append, lambda: len(inputs) == 1)
    assert len(inputs) == 1
    sf.write(path, np.zeros(rate), rate)
    with pytest.raises(Problem, match="No Bengali speech"):
        bengali(studio, path, progress.append, lambda: False)
    assert len(inputs) == 1


@pytest.mark.skipif(
    os.environ.get("VJ_SWARA_TESTS") != "1" or "VJ_MODELS" not in os.environ,
    reason="Requires Tiny Swara and Bengali Zipformer",
)
def test_bengali_cue_silence_with_swara(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    path = tmp_path / "speech.wav"
    studio.render(
        Order(text="আমাদের গ্রামে একটি নদী আছে।", voice="swara", pause=0),
        path,
        lambda _: None,
    )
    speech, rate = sf.read(path)
    silence = np.zeros(2 * rate)
    sf.write(path, np.concatenate((speech, silence, speech, silence)), rate)
    assert 2 * len(speech) + 2 * len(silence) < 12 * rate
    cues = bengali(studio, path, lambda _: None, lambda: False)
    assert len(cues) == 2
    for i, cue in enumerate(cues):
        start = i * (len(speech) + len(silence)) / rate
        end = start + len(speech) / rate
        assert start - 0.23 <= cue["start"] < end
        assert cue["start"] < cue["end"] <= end + 0.23
        assert "নদী" in cue["text"]
        starts = cue["wordStarts"]
        assert len(starts) == len(cue["text"].split())
        assert cue["start"] <= starts[0] < starts[-1] < cue["end"]
        assert all(a < b for a, b in itertools.pairwise(starts))
    print("Bengali pause cues", cues)


def test_word_starts_use_real_subword_positions_and_reject_ambiguous_matches():
    text = "আমাদের নদী আছে।"
    tokens = [" আমাদের", " ন", "দ", "ী", "▁আছে", "।"]
    times = [0.0, 0.4, 0.52, 0.59, 0.79, 1.04]
    assert word_starts(text, tokens, times, 3.25, 4.5) == [3.25, 3.65, 4.04]
    assert word_starts(text, tokens, times[:-1], 0, 2) is None
    assert word_starts(text, tokens, times, 0, 1) is None
    assert word_starts(text, tokens, [0] * len(tokens), 0, 2) is None
    assert word_starts(text, tokens, [-0.1, *times[1:]], 0, 2) is None
    assert word_starts(text, tokens, [float("nan"), *times[1:]], 0, 2) is None
    assert word_starts(text, [text], [0.2], 0, 2) is None
    assert word_starts(text + " আবার", tokens, times, 0, 2) is None


def test_pitch_only_for_original_bengali_narrators():
    from pydantic import ValidationError

    defaults = {"text": "সকাল", "voice": "swara"}
    assert Order(**defaults).pitch == 0
    for pitch in (-3, 0, 3):
        assert Order(**defaults, pitch=pitch).pitch == pitch
    for invalid in (-4, 4, 1.2, True, "2"):
        with pytest.raises(ValidationError):
            Order(**defaults, pitch=invalid)
    for voice in ("en", "auto", "bn", "bilingual"):
        with pytest.raises(ValidationError):
            Order(voice=voice, text="Hello", pitch=2, noncommercial=True)
    with pytest.raises(ValidationError):
        Order(**defaults, pitch=1, profile="a" * 32, consent=True)


def measured_f0(samples, rate):
    """Median of strong local autocorrelation peaks on voiced frames."""
    values = []
    step = rate // 100
    for start in range(0, len(samples) - 5 * step, step):
        x = samples[start : start + 5 * step].astype(np.float64)
        x -= x.mean()
        if x.std() < 0.01:
            continue
        corr = np.correlate(x, x, "full")[len(x) - 1 :]
        corr /= corr[0]
        region = corr[rate // 440 : rate // 70]
        peaks = np.flatnonzero(
            (region[1:-1] >= region[:-2]) & (region[1:-1] > region[2:])
        ) + 1
        peaks = peaks[region[peaks] >= max(0.48, region.max() * 0.9)]
        if len(peaks):
            values.append(rate / (rate // 440 + peaks[0]))
    assert len(values) > 25
    return float(np.median(values))


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires the installed Tiny Swara model",
)
def test_measured_pitch_for_both_bengali_narrators(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    for voice in ("swara", "swara_m"):
        f0 = []
        lengths = []
        for pitch in (-3, 0, 3):
            path = tmp_path / f"{voice}-{pitch}.wav"
            studio.render(
                Order(text="আমাদের গ্রামে একটি নদী আছে। ভোরে সেখানে নৌকা চলতে শুরু করে।",
                      voice=voice, pitch=pitch, pause=0),
                path,
                lambda _: None,
            )
            samples, rate = sf.read(path)
            assert rate == 22050 and np.isfinite(samples).all()
            lengths.append(len(samples))
            f0.append(measured_f0(samples, rate))
        print(voice, "median F0", f0, "frames", lengths)
        assert max(lengths) / min(lengths) < 1.04
        # Relative controls. Median changes vary by speaker and prosody.
        assert 1.06 < f0[1] / f0[0] < 1.35
        assert 1.06 < f0[2] / f0[1] < 1.35


def test_bengali_hint_scope_tokens_and_input_limits(tmp_path):
    args = {"action": "transcribe", "source": "1" * 32, "language": "bn"}
    req = Order(**args, bengali_hints=["কোড", "কোড", "পিন"])
    assert req.bengali_hints == ["কোড", "পিন"]
    for invalid in [[""], ["a"], [" / "], ["ক:৯"], ["শহর গ্রাম"], ["া"], ["ক" * 41], ["ক"] * 25]:
        with pytest.raises(ValidationError):
            Order(**args, bengali_hints=invalid)
    for other in [{"text": "One"}, dict(args, language="auto"), dict(args, translate=True)]:
        with pytest.raises(ValidationError):
            Order(**other, bengali_hints=["নদী"])
    path = tmp_path / "tokens.txt"
    path.write_text("▁কো 1\nড 2\n▁প 3\nি 4\nন 5\n", encoding="utf8")
    tokens = hint_tokens(path, req.bengali_hints)
    assert tokens == {"কোড": "▁কো ড", "পিন": "▁প ি ন"}
    with pytest.raises(Problem):
        hint_tokens(path, ["নদী"])


def test_second_pass_keeps_original_when_no_gain_or_loss():
    hints = {"কোড": "▁কো ড", "পিন": "▁প ি ন"}
    calls = []
    model = SimpleNamespace(decode_stream=lambda stream: None)
    first = SimpleNamespace(text="কোড তিন", timestamps=[0.0, 0.5])
    second = SimpleNamespace(text="পিন", timestamps=[0.1])

    def create_stream(hotwords=None):
        calls.append(hotwords)
        return SimpleNamespace(accept_waveform=lambda *_: None, result=second if hotwords else first)

    model.create_stream = create_stream
    assert decode_region(model, 22050, [], hints, lambda: False) is first
    assert calls == [None, "▁প ি ন"]
    second.text = "কোড পিন"
    assert decode_region(model, 22050, [], hints, lambda: False) is second
    second.text = first.text
    assert decode_region(model, 22050, [], hints, lambda: False) is first
    with pytest.raises(Problem, match="cancelled"):
        decode_region(model, 22050, [], hints, lambda: True)
    calls.clear()
    first.text = "কোড পিন।"
    assert decode_region(model, 22050, [], hints, lambda: False) is first
    assert calls == [None]
    first.text = "কোড কোড তিন"
    second.text = "কোড পিন তিন"
    assert decode_region(model, 22050, [], hints, lambda: False) is first


@pytest.mark.skipif(
    os.getenv("VJ_ROUNDTRIP") != "1" or os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires authorized noncommercial MMS, Tiny Swara and Zipformer",
)
def test_digit_label_recognition_with_explicit_terms(tmp_path):
    # Isolate the random MMS waveform seed from the engine and other tests.
    import subprocess
    import sys

    subprocess.run(
        [sys.executable, "-B", "-X", "utf8", "-c", (
            "from pathlib import Path; import sys, onnxruntime; "
            "from test_bengali import check_labels; "
            "onnxruntime.set_seed(2026); check_labels(Path(sys.argv[1]))"
        ), str(tmp_path)],
        cwd=Path(__file__).resolve().parent, check=True, timeout=180,
    )


def check_labels(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    examples = [
        ("আমার কোড ২০৩৪।", "আমার কোড দুই শূন্য তিন চার"),
        ("ফোন ০১০২৩ ৪৫৬ ৭৮৯।", "ফোন শূন্য এক শূন্য দুই তিন চার পাঁচ ছয় সাত আট নয়"),
        ("পিন নম্বর ০০১২৩।", "পিন নম্বর শূন্য শূন্য এক দুই তিন"),
    ]
    terms = ["কোড", "ফোন", "পিন", "শূন্য"]

    def read(path, words):
        req = Order(action="transcribe", source="a" * 32, language="bn", bengali_hints=words)
        cues = recognize(studio, path, req, lambda _: None, lambda: False)
        for cue in cues:
            starts = cue["wordStarts"]
            assert cue["start"] <= starts[0] < cue["end"]
            assert starts == sorted(set(starts)) and starts[-1] < cue["end"]
            assert len(starts) == len(cue["text"].split())
        return unicodedata.normalize("NFC", " ".join(c["text"] for c in cues))

    cases = []
    for voice in ["bn", "swara"]:
        for i, (text, expected) in enumerate(examples):
            path = tmp_path / f"{voice}-{i}.wav"
            studio.render(Order(voice=voice, noncommercial=True, text=text), path, lambda _: None)
            cases.append((path, unicodedata.normalize("NFC", expected)))
    initial = [read(path, []) for path, _ in cases]
    for index, (path, expected) in enumerate(cases):
        result = read(path, terms)
        print(path.name, initial[index], "=>", result)
        assert result.rstrip("।.!?") == expected
    assert [read(path, []) for path, _ in cases] == initial
