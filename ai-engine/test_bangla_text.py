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
        ("২০২৬-১২-২৪", "চব্বিশ ডিসেম্বর দুই হাজার ছাব্বিশ"),
        ("29/02/2024", "ঊনত্রিশ ফেব্রুয়ারি দুই হাজার চব্বিশ"),
        ("২০২৩-০২-২৯", "দুই শূন্য দুই তিন শূন্য দুই দুই নয়"),
        ("#2026-12-24", "দুই শূন্য দুই ছয় এক দুই দুই চার"),
        ("১০:৩০", "দশটা ত্রিশ মিনিট"),
        ("00:05", "রাত বারোটা পাঁচ মিনিট"),
        ("9:00", "নয়টা"),
        ("25:70", "দুই পাঁচ সাত শূন্য"),
        ("#10:30", "এক শূন্য তিন শূন্য"),
        ("১০টা ৩০ মিনিট", "দশটা ত্রিশ মিনিট"),
        ("৮টি বিভাগ", "আটটি বিভাগ"),
        ("৳১,২৫০.৫০", "এক হাজার দুইশ পঞ্চাশ টাকা পঞ্চাশ পয়সা"),
        ("৳ 1,00,001.05", "এক লাখ এক টাকা পাঁচ পয়সা"),
        ("৳০.৫", "শূন্য টাকা পঞ্চাশ পয়সা"),
        ("৳১২.০০", "বারো টাকা"),
        ("৳১২.০০৭", "বারো দশমিক শূন্য শূন্য সাত টাকা"),
        ("1234567890", "এক দুই তিন চার পাঁচ ছয় সাত আট নয় শূন্য"),
    ],
)
def test_number(text, expected):
    assert normalize(text).lstrip("# ") == unicodedata.normalize("NFC", expected)


@pytest.mark.parametrize(
    ("text", "expected"),
    [
        ("১০:৩০টায়", "দশটা ত্রিশ মিনিটে"),
        ("১০:৩০টায়", "দশটা ত্রিশ মিনিটে"),
        ("৯:০০ টায়", "নয়টায়"),
        ("09:15টা", "নয়টা পনেরো মিনিট"),
        ("৬:০০টার", "ছয়টার"),
        ("6:20 টার", "ছয়টা বিশ মিনিটের"),
        ("১০:৩০ মিনিটে", "দশটা ত্রিশ মিনিটে"),
        ("১০:৩০ মিনিটের", "দশটা ত্রিশ মিনিটের"),
        ("১০:৩০-এ", "দশটা ত্রিশ মিনিটে"),
        ("১০:৩০-টায়", "দশটা ত্রিশ মিনিটে"),
        ("৯:০০-এর", "নয়টার"),
        ("রাত ০০:০৫", "রাত বারোটা পাঁচ মিনিট"),
        ("রাত 00:00টায়", "রাত বারোটায়"),
        ("00:05 মিনিট", "রাত বারোটা পাঁচ মিনিট"),
    ],
)
def test_clock_inflection_and_source_offsets(text, expected):
    from narration import pieces

    script = f"সভা {text} শুরু হবে।"
    spoken = unicodedata.normalize("NFC", f"সভা {expected} শুরু হবে।")
    for language in ("bn", "auto"):
        assert list(pieces(script, language)) == [("bn", spoken, len(script))]


def test_clock_boundaries_keep_codes_and_plain_english():
    from narration import pieces

    for code in ("#10:30", "25:45টায়", "১০:৬০", "১০:৩০০", "১:১০:৩০", "১০:৩০টাকা"):
        assert "মিনিট" not in normalize(code)
    assert normalize("সময়:১০:৩০") == "সময়: দশটা ত্রিশ মিনিট"
    english = "Meet at 10:30 tomorrow."
    assert list(pieces(english, "auto")) == [("en", english, len(english))]
    first = "সকাল ১০:৩০ টায়।"
    script = first + "\r\nরাত ০০:০৫ মিনিটে।"
    parts = list(pieces(script, "auto"))
    assert [end for _, _, end in parts] == [len(first), len(script)]
    assert [words for _, words, _ in parts] == [
        "সকাল দশটা ত্রিশ মিনিটে ।",
        "রাত বারোটা পাঁচ মিনিটে ।",
    ]


def test_bengali_limits_and_titles():
    assert len(set(SMALL)) == 100
    assert list(chunks("ডা. রহমান ৩ কিমি. হেঁটেছেন।", "bn")) == [
        ("bn", "ডাক্তার রহমান তিন কিলোমিটার হেঁটেছেন।")
    ]
    assert list(chunks("Dr. Rose paid 150.50 today.", "auto")) == [
        ("en", "Doctor Rose paid 150.50 today.")
    ]
    assert list(chunks("মোঃ করিম ২০ মি.লি. নিয়েছেন।", "bn")) == [
        ("bn", unicodedata.normalize("NFC", "মোহাম্মদ করিম বিশ মিলিলিটার নিয়েছেন।"))
    ]
    assert list(chunks("নং ২৩ গতি ৪০ কিমি/ঘণ্টা", "bn")) == [
        ("bn", "নম্বর তেইশ গতি চল্লিশ কিলোমিটার প্রতি ঘণ্টা")
    ]
    pieces = list(chunks("পরিমাণ ১২৩৪৫৬৭৮৯ " * 100, "bn"))
    assert len(pieces) > 10 and all(
        len(p) <= 210 and not any(c.isdigit() for c in p) for _, p in pieces
    )


def test_spoken_values_keep_source_offsets():
    from narration import pieces

    text = "তারিখ ২০২৬-১২-২৪। সকাল ১০:৩০, মূল্য ৳ ১,২৫০.৫০।"
    spoken = list(pieces(text, "auto"))
    assert [end for _, _, end in spoken] == [text.index("।") + 1, len(text)]
    assert "চব্বিশ ডিসেম্বর" in spoken[0][1]
    assert list(chunks("2026-১২-২৪", "auto")) == [
        ("bn", unicodedata.normalize("NFC", "চব্বিশ ডিসেম্বর দুই হাজার ছাব্বিশ"))
    ]
    assert "দশটা ত্রিশ মিনিট" in spoken[-1][1]
    assert unicodedata.normalize("NFC", "টাকা পঞ্চাশ পয়সা") in spoken[-1][1]
    assert list(chunks("At 10:30 on 2026-12-24.", "en")) == [
        ("en", "At 10:30 on 2026-12-24.")
    ]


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
