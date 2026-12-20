"""Bengali front-end fixtures and an optional local acoustic check."""

import os
import unicodedata
from pathlib import Path

import numpy as np
import pytest
import soundfile as sf
from adapters import Studio, chunks
from bangla_text import SMALL, normalize
from recognition import recognize
from server import Order


@pytest.mark.parametrize(
    ("text", "expected"),
    [
        ("০", "শূন্য"),
        ("২৫", "পঁচিশ"),
        ("2026", "দুই হাজার ছাব্বিশ"),
        ("১,২৩,৪৫৬", "এক লাখ তেইশ হাজার চারশ ছাপ্পান্ন"),
        ("10,000,000", "এক কোটি"),
        ("৫.০৭%", "পাঁচ দশমিক শূন্য সাত শতাংশ"),
        ("-৩", "ঋণাত্মক তিন"),
        ("০১৭", "শূন্য এক সাত"),
        ("#123", "এক দুই তিন"),
        ("12/03/2026", "এক দুই শূন্য তিন দুই শূন্য দুই ছয়"),
        ("1234567890", "এক দুই তিন চার পাঁচ ছয় সাত আট নয় শূন্য"),
    ],
)
def test_number(text, expected):
    assert normalize(text).lstrip("# ") == unicodedata.normalize("NFC", expected)


def test_bengali_limits_and_titles():
    assert len(set(SMALL)) == 100
    assert list(chunks("ডা. রহমান ৩ কিমি. হেঁটেছেন।", "bn")) == [
        ("bn", "ডাক্তার রহমান তিন কিলোমিটার হেঁটেছেন।")
    ]
    assert list(chunks("Dr. Rose paid 150.50 today.", "auto")) == [
        ("en", "Doctor Rose paid 150.50 today.")
    ]
    pieces = list(chunks("পরিমাণ ১২৩৪৫৬৭৮৯ " * 100, "bn"))
    assert len(pieces) > 10 and all(
        len(p) <= 210 and not any(c.isdigit() for c in p) for _, p in pieces
    )


@pytest.mark.skipif(
    os.getenv("VJ_ROUNDTRIP") != "1" or not os.getenv("VJ_MODELS"),
    reason="Authorized noncommercial MMS and Zipformer test",
)
def test_bangla_number_inference(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    for i, text in enumerate(
        [
            "আমি আজ ২৫ টাকা দিয়ে একটি বই কিনেছি।",
            "ডা. রহমান প্রতিদিন ৩ কিমি. হাঁটেন।",
            "আজ তাপমাত্রা ২৫.৫ ডিগ্রি।",
        ]
    ):
        path = tmp_path / f"{i}.wav"
        studio.render(
            Order(text=text, voice="bn", noncommercial=True), path, lambda _: None
        )
        signal, rate = sf.read(path)
        assert (
            rate == 22050
            and len(signal) > rate
            and np.isfinite(signal).all()
            and np.std(signal) > 0.005
        )
        result = recognize(
            studio,
            path,
            Order(action="transcribe", source="a" * 32, language="bn"),
            lambda _: None,
            lambda: False,
        )
        transcript = " ".join(c["text"] for c in result)
        print(text, round(len(signal) / rate, 2), transcript)
        expected = ("পঁচিশ", "তিন কিলোমিটার", "পঁচিশ দশমিক পাঁচ")[i]
        assert expected in unicodedata.normalize("NFC", transcript)
