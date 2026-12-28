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


@pytest.mark.parametrize("converted", [False, True])
def test_english_weak_word_edges_and_quoted_clauses(converted):
    body = voice()[4400:-4400]
    soft = (0.006 * np.sin(2 * np.pi * 180 * np.arange(220 * 14) / 22050)).astype("float32")
    raw = np.concatenate([soft, body, soft[::-1]])
    result = SpeechFragment(raw, "en", 0, "morning", True, True, converted).output()
    assert len(result) == len(raw)
    np.testing.assert_array_equal(result[66:-66], raw[66:-66])
    for phrase in ["“Please wait,”", '"Check:"', "(Listen…)", "‘Next—’", "“Ready;”]"]:
        raw = voice()
        result = SpeechFragment(raw, "en", 0, phrase, right=True, converted=converted).output()
        assert len(result) == len(raw)


@pytest.mark.parametrize("language, phrase", [("en", "meeting"), ("bn", "বলুন")])
def test_hard_converted_switch_preserves_word_and_outer_edges(language, phrase):
    raw = voice()[4400:-4400].copy()
    raw[0] = 0.06
    joined = SpeechFragment(raw, language, 0, phrase, left=True, converted=True).output()
    assert joined[0] == 0 and raw[0] == 0.06
    np.testing.assert_array_equal(joined[12:], raw[12:])
    assert SpeechFragment(raw, language, 0, phrase, converted=True).output() is raw
    unconverted = SpeechFragment(raw, language, 0, phrase, left=True).output()
    np.testing.assert_array_equal(unconverted, raw)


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


@pytest.mark.parametrize("language", ["bn", "en"])
@pytest.mark.parametrize("converted", [False, True])
@pytest.mark.parametrize("tail", [False, True])
def test_switch_retains_one_quiet_fricative_frame(language, converted, tail):
    # One low-level, high frequency frame can be the only evidence of an
    # initial or final consonant before a long quiet interval.
    raw = voice()
    raw[880:1100] = 0.0021 * np.sin(2 * np.pi * 5800 * np.arange(220) / 22050)
    if tail:
        raw = raw[::-1].copy()
    result = SpeechFragment(raw, language, 0, "word", not tail, tail, converted).output()
    removed = len(raw) - len(result)
    assert 0 <= removed <= 660
    if tail:
        raw, result = raw[::-1], result[::-1]
    np.testing.assert_array_equal(result[880 - removed:], raw[880:])


def test_short_fragment_protects_a_burst_in_a_partially_trimmed_frame():
    data = np.zeros(14 * 220, dtype=np.float32)
    data[660:880] = np.tile([0.0012, -0.0012], 110)
    data[11 * 220:] = 0.08
    result = SpeechFragment(data, "en", 0, "soft", left=True).output()
    assert len(data) - len(result) == 440
    np.testing.assert_array_equal(result[220:], data[660:])


def test_keep_soft_onsets_and_active_edges():
    for onset in (np.array([0.04]), np.tile([0.003, -0.003], 100)):
        raw = voice()
        raw[880:880 + len(onset)] = onset
        result = SpeechFragment(raw, "en", 0, "file", left=True).output()
        assert len(result) == len(raw)
        np.testing.assert_array_equal(result[880:], raw[880:])
    raw = voice()[4400:-4400]
    np.testing.assert_array_equal(SpeechFragment(raw, "en", 0, "day", True, True).output(), raw)


def test_long_switch_padding_needs_a_clear_onset_and_protects_weak_sounds():
    tone = np.tile(voice()[4400:-4400], 4)
    padded = np.pad(tone, 35 * 220)
    original = padded.copy()
    joined = SpeechFragment(padded, "bn", 0, "চার", True, True).output()
    assert len(joined) == len(tone) + 2 * 1100
    np.testing.assert_array_equal(joined[1100:-1100], tone)
    np.testing.assert_array_equal(padded, original)
    clause = SpeechFragment(padded, "bn", 0, "চার,", True, True).output()
    np.testing.assert_array_equal(clause[1100:], padded[35 * 220:])
    # Protect a weak low frequency signal below the ordinary edge detector.
    padded[24 * 220:25 * 220] = 0.006 * np.sin(np.arange(220) / 12)
    guarded = SpeechFragment(padded, "bn", 0, "চার", True, False).output()
    assert len(guarded) == len(padded) - 20 * 220
    np.testing.assert_array_equal(guarded[220:], padded[21 * 220:])
    unknown = np.zeros_like(padded)
    assert len(SpeechFragment(unknown, "en", 0, "PIN", True).output()) == len(unknown) - 20 * 220


def test_swara_drift_is_not_a_word_and_a_quiet_voiced_onset_is_not_drift():
    tone = voice()[4400:-4400]
    for frequency in [32, 180]:
        start = (0.018 * np.sin(2 * np.pi * frequency * np.arange(20 * 220) / 22050)).astype("float32")
        raw = np.concatenate([start, tone])
        fragment = SpeechFragment(raw, "bn", 0, "দিন", left=True)
        result = fragment.output()
        if frequency == 32:
            assert 0 < len(raw) - len(result) <= 15 * 220
        else:
            assert len(result) == len(raw)
        np.testing.assert_array_equal(result[-len(tone):], tone)


def test_converted_turns_keep_extra_margin_and_do_not_assume_swara_drift():
    raw = voice()
    converted = SpeechFragment(raw, "bn", 0, "বাড়ি", True, True, converted=True)
    result = converted.output()
    assert len(result) == len(raw) - 2 * 4400 + (8 + 12) * 220
    np.testing.assert_array_equal(result[1760:-2640], raw[4400:-4400])
    raw[:4400] = 0.018 * np.sin(2 * np.pi * 32 * np.arange(4400) / 22050)
    converted.right = False
    assert len(converted.output()) == len(raw)
    converted.left = False
    assert converted.output() is raw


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


@pytest.mark.skipif(os.getenv("VJ_BILINGUAL") != "1" or not os.getenv("VJ_MODELS"),
                    reason="Requires local Tiny Swara and Piper")
def test_quoted_english_sentence_has_one_selected_pause(tmp_path, monkeypatch):
    from adapters import Studio
    from server import Order

    studio = Studio(Path(os.environ["VJ_MODELS"]))
    output = SpeechFragment.output
    lengths = []

    def observe(fragment):
        result = output(fragment)
        assert not fragment.left and not fragment.right
        lengths.append(len(result))
        return result

    monkeypatch.setattr(SpeechFragment, "output", observe)
    for separator, pause, paragraph, frames in [
        (" ", 240, 510, 5292), (" ", 0, 510, 0),
        ("\r\n", 240, 510, 11245), ("\r\n", 240, 0, 0),
    ]:
        lengths.clear()
        text = "“Take your time.”" + separator + "আমরা অপেক্ষা করছি।"
        req = Order(text=text, voice="bilingual", pause=pause, paragraph_pause=paragraph)
        path = tmp_path / "quotes.wav"
        studio.render(req, path, lambda _: None)
        pcm, rate = sf.read(path, dtype="int16")
        assert rate == 22050 and len(lengths) == 2 and req.text == text
        assert sum(lengths) + frames == len(pcm)
        assert not pcm[lengths[0]:lengths[0] + frames].any()
        assert pcm[:lengths[0]].any() and pcm[-lengths[1]:].any()
