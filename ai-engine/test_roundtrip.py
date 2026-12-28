"""Opt-in synthetic speech round trip. Never reads the desktop audio library."""

import json
import os
import time
import unicodedata
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import pytest
import soundfile as sf
from adapters import Studio
from recognition import recognize
from server import Order

SAMPLES = [
    (
        "en",
        "The morning ferry leaves the river bank at seven. We will wait beside the old wooden bridge.",
    ),
    ("bn", "আমাদের গ্রামের পাশে একটি নদী আছে। প্রতিদিন সকালে আমরা নদীর ধারে হাঁটতে যাই।"),
    (
        "en",
        "Rain fell on the roof all afternoon. The children read a story by the window.",
    ),
    ("bn", "আজ বিকেলে প্রচুর বৃষ্টি হয়েছে। শিশুরা জানালার পাশে বসে গল্পের বই পড়ছে।"),
    ("en", "Please bring a glass of water and leave it on the kitchen table."),
    ("bn", "এক গ্লাস পানি নিয়ে এসে রান্নাঘরের টেবিলের উপর রাখুন।"),
    ("auto", "The train leaves at noon. আমি আজ বাড়ি যাব।"),
]


def words(text):
    return "".join(
        c
        for c in unicodedata.normalize("NFC", text.lower())
        if not unicodedata.category(c).startswith("P")
    ).split()


def distance(reference, hypothesis):
    previous = list(range(len(hypothesis) + 1))
    for i, word in enumerate(reference):
        row = [i + 1]
        for j, other in enumerate(hypothesis):
            row.append(
                min(previous[j] + (word != other), row[j] + 1, previous[j + 1] + 1)
            )
        previous = row
    return previous[-1]


def test_word_edits():
    assert distance(words("Hello world."), words("HELLO, world!")) == 0
    assert distance(words("a b c"), words("b c e")) == 2
    assert distance(words("কথা।"), words("কথা")) == 0
    assert distance(words("বাংলা"), words("Bangla")) == 1


def test_language_reset_on_cached_decoder(tmp_path):
    calls = []

    def transcribe(data, **kwargs):
        calls.append((kwargs["language"], kwargs["translate"], kwargs["detect_language"]))
        assert kwargs["no_context"] and not kwargs["abort_callback"]()
        return [SimpleNamespace(t0=0, t1=5, text="Test")]

    studio = Studio(tmp_path)
    studio.cache["asr"] = SimpleNamespace(transcribe=transcribe)
    wav = tmp_path / "fixture.wav"
    sf.write(wav, np.zeros(22050, dtype="float32"), 22050)
    for lang, translate in [("en", False), ("auto", False), ("bn", True), ("auto", False)]:
        order = Order(action="transcribe", source="a"*32, language=lang, translate=translate)
        recognize(studio, wav, order, lambda _: None, lambda: False)
    assert calls == [("en", False, False), ("", False, False), ("bn", True, False), ("", False, False)]


@pytest.mark.skipif(
    os.getenv("VJ_BILINGUAL") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Whisper, Piper and Tiny Swara packs",
)
def test_installed_automatic_language_after_translation(tmp_path, capfd):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    paths = {}
    for voice, text in [("en", "We have a meeting in the morning."),
                        ("swara", "আজ সকালে নদীর পাশে বসে পাখির ডাক শুনেছি।")]:
        paths[voice] = tmp_path / (voice + ".wav")
        studio.render(Order(text=text, voice=voice), paths[voice], lambda _: None)
    model = None
    for lang, translation in [("en", False), ("auto", False), ("bn", True), ("auto", False)]:
        wav = paths["swara" if translation else "en"]
        order = Order(action="transcribe", source="a"*32, language=lang, translate=translation)
        cues = recognize(studio, wav, order, lambda _: None, lambda: False)
        if model is None:
            model = studio.cache["asr"]
        assert model is studio.cache["asr"]
        assert all(0 <= row["start"] < row["end"] <= sf.info(wav).duration for row in cues)
        if not translation:
            assert "meeting" in words(" ".join(row["text"] for row in cues))
    assert "unknown language" not in capfd.readouterr().err.lower()


@pytest.mark.skipif(
    os.environ.get("VJ_ROUNDTRIP") != "1" or "VJ_MODELS" not in os.environ,
    reason="Requires eligible noncommercial bilingual evaluation",
)
def test_synthetic_measurements(tmp_path):
    """Check signal, timing, and a coarse Bengali script and edit regression threshold."""
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    rows = []
    for lang, script in SAMPLES:
        wav = tmp_path / "generated.wav"
        order = Order(text=script, voice=lang, language=lang, noncommercial=True)
        start = time.monotonic()
        studio.render(order, wav, lambda _: None)
        render = time.monotonic() - start
        signal, sr = sf.read(wav)
        assert (
            sr == 22050 and np.isfinite(signal).all() and np.max(np.abs(signal)) > 0.01
        )
        start = time.monotonic()
        cues = recognize(studio, wav, order, lambda _: None, lambda: False)
        elapsed = time.monotonic() - start
        transcript = " ".join(c["text"] for c in cues)
        if lang == "bn":
            assert any("অ" <= c <= "হ" for c in transcript)
            assert distance(words(script), words(transcript)) < len(words(script)) * 0.6
        assert transcript.strip() and all(
            0 <= c["start"] < c["end"] <= len(signal) / sr for c in cues
        )
        rows.append(
            {
                "language": lang,
                "script": script,
                "transcript": transcript,
                "words": len(words(script)),
                "edits": distance(words(script), words(transcript)),
                "audio_seconds": round(len(signal) / sr, 3),
                "render_seconds": round(render, 3),
                "asr_seconds": round(elapsed, 3),
                "peak": round(np.abs(signal).max(), 5),
                "near_full_scale": int((np.abs(signal) > 0.999).sum()),
            }
        )
    output = Path(__file__).resolve().parents[1] / "artifacts"
    output.mkdir(exist_ok=True)
    path = output / f"roundtrip-{time.time_ns()}.json"
    with path.open("x", encoding="utf8") as report:
        json.dump(
            {
                "scope": "Synthetic round trip. Includes synthesis, transcript and formatting errors. No general quality estimate.",
                "results": rows,
            },
            report,
            indent=2,
            ensure_ascii=False,
        )
    print("Measurements written to", path.name)
