"""Switches inside a sentence must not introduce another pause or erase speech."""
import os
from pathlib import Path

import numpy as np
import pytest
import soundfile as sf
from speech_join import SpeechFragment


def voice(peak=0.1):
    signal = peak * np.sin(2 * np.pi * 220 * np.arange(11000) / 22050)
    return np.pad(signal.astype(np.float32), 4400, constant_values=0.001)


def test_only_internal_switches_change_and_keep_margins():
    raw = voice()
    original = raw.copy()
    first = SpeechFragment(raw, "swara", 0, "আজ")
    second = SpeechFragment(raw, "en", 0, "office")
    last = SpeechFragment(raw, "swara", 0, "থেকে")
    first.connect(second)
    second.connect(last)
    assert len(first.output()) == len(last.output()) == len(raw) - 3300
    middle = second.output()
    assert len(middle) == len(raw) - 6600 and middle[0] == middle[-1] == 0
    np.testing.assert_array_equal(raw, original)
    np.testing.assert_array_equal(middle[1100:-1100], raw[4400:-4400])
    np.testing.assert_array_equal(first.output()[:4400], raw[:4400])
    np.testing.assert_array_equal(last.output()[-4400:], raw[-4400:])


def test_preserve_sentences_same_language_short_fragments_and_clauses():
    raw = voice()
    first = SpeechFragment(raw, "en", 0, "please")
    second = SpeechFragment(raw, "en", 0, "wait")
    third = SpeechFragment(raw, "swara", 1, "আজ,")
    first.connect(second)
    second.connect(third)
    assert first.output() is second.output() is third.output() is raw
    short = SpeechFragment(raw[:2200], "en", 1, "OK")
    third.connect(short)
    assert short.output() is short.samples
    assert len(third.output()) == len(raw)


def test_keep_soft_onsets_and_active_edges():
    for onset in (np.array([0.04]), np.tile([0.003, -0.003], 100)):
        raw = voice()
        raw[880:880 + len(onset)] = onset
        result = SpeechFragment(raw, "en", 0, "file", left=True).output()
        assert len(result) == len(raw)
        np.testing.assert_array_equal(result[880:], raw[880:])
    raw = voice()[4400:-4400]
    np.testing.assert_array_equal(SpeechFragment(raw, "en", 0, "day", True, True).output(), raw)


def test_limit_loudness_without_boosting_or_cutting_too_much():
    for peak in (0.08, 0.4, 0.95):
        raw = voice(peak)
        result = SpeechFragment(raw, "en", 0, "file", True, True).output()
        assert len(result) >= len(raw) // 2
        gain = np.max(result) / np.max(raw)
        assert 0.6299 <= gain <= 1
        assert (gain < 1) == (peak > 0.1)


@pytest.mark.skipif(os.getenv("VJ_BILINGUAL") != "1" or not os.getenv("VJ_MODELS"),
                    reason="Requires local Tiny Swara and Piper")
def test_real_internal_switches(tmp_path, monkeypatch):
    from adapters import Studio
    from server import Order

    studio = Studio(Path(os.environ["VJ_MODELS"]))
    output = SpeechFragment.output
    windows = []

    def observe(fragment):
        result = output(fragment)
        if not (fragment.left or fragment.right):
            assert result is fragment.samples
        windows.append((fragment.sentence, fragment.left, fragment.right, len(fragment.samples), len(result)))
        return result

    monkeypatch.setattr(SpeechFragment, "output", observe)
    for text, switches in [
        ("আজ আমি office থেকে বাসায় ফিরেছি। Please call আমাকে tomorrow morning.\rআজ আবার দেখা হবে।", 4),
        ("আজ আবার দেখা হবে।", 0),
        ("Please call tomorrow morning.", 0),
    ]:
        windows.clear()
        order = Order(voice="bilingual", text=text, pause=240, paragraph_pause=510)
        path = tmp_path / "mixed.wav"
        studio.render(order, path, lambda _: None)
        samples, rate = sf.read(path, dtype="int16")
        assert rate == 22050 and np.any(samples)
        assert sum(w[1] for w in windows) == sum(w[2] for w in windows) == switches
        assert any(w[3] > w[4] for w in windows) == bool(switches)
        pauses = iter([5292, 11245] if switches else [])
        offset = 0
        for i, (sentence, _, _, _, length) in enumerate(windows):
            if i and windows[i - 1][0] != sentence:
                gap = next(pauses)
                assert not np.any(samples[offset:offset + gap])
                offset += gap
            offset += length
        assert not list(pauses) and offset == len(samples)
        print("Switches", switches, "frames", len(samples))
