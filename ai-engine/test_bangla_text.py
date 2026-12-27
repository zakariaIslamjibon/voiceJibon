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
        ("৳১,২৫০.৫০", "এক হাজার দুইশো পঞ্চাশ টাকা পঞ্চাশ পয়সা"),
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


def test_bengali_identifier_offsets_and_grouped_phone_numbers():
    from narration import pieces

    expected = "শূন্য এক শূন্য শূন্য শূন্য এক দুই তিন চার পাঁচ ছয়"
    for number in ("০১০০০ ১২৩ ৪৫৬", "01000-123456", "০১০০০১২৩৪৫৬", "01000 ১২৩-456"):
        assert normalize(number) == unicodedata.normalize("NFC", expected)
        first = "ফোন " + number + "।"
        script = first + "\r\nকোড: ২৩০৪।"
        parts = list(pieces(script, "auto"))
        assert [end for _, _, end in parts] == [len(first), len(script)]
        assert parts[0][1] == unicodedata.normalize("NFC", "ফোন " + expected + " ।")
        assert parts[1][1] == "কোড দুই তিন শূন্য চার ।"
    assert normalize("+৮৮০ ১০০০ ১২৩ ৪৫৬").startswith("প্লাস আট আট শূন্য এক শূন্য শূন্য শূন্য এক দুই তিন")
    assert normalize("পিন ১২৩৪") == "পিন এক দুই তিন চার"
    assert normalize("ওটিপি: ০০১২৩") == "ওটিপি শূন্য শূন্য এক দুই তিন"
    assert normalize("কোড\n১২৩") == "কোড একশ তেইশ"
    assert normalize("কোড ২০২৬-১২-২৪") == "কোড চব্বিশ ডিসেম্বর দুই হাজার ছাব্বিশ"
    assert normalize("মূল্য ৳ ১২৩.৫০") == unicodedata.normalize("NFC", "মূল্য একশো তেইশ টাকা পঞ্চাশ পয়সা")
    assert normalize("কোড ১২৩.৫০") == "কোড একশ তেইশ দশমিক পাঁচ শূন্য"
    assert normalize("১২৩ ৪৫৬") == "একশ তেইশ চারশ ছাপ্পান্ন"
    assert list(chunks("Call 01000 123 456", "auto")) == [("en", "Call 01000 123 456")]


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires the local Tiny Swara and Bangla Zipformer packs",
)
def test_bengali_digit_inference(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    examples = [
        ("আমার কোড ২০৩৪।", "দুই শূন্য তিন চার"),
        ("ফোন ০১০২৩ ৪৫৬ ৭৮৯।", "শূন্য এক শূন্য দুই তিন চার পাঁচ ছয় সাত আট নয়"),
        ("পিন নম্বর ০০১২৩।", "শূন্য শূন্য এক দুই তিন"),
        ("ডা. রহমান প্রতিদিন ৩কিমি. হাঁটেন।", "তিন কিলোমিটার"),
    ]
    for index, (text, expected) in enumerate(examples):
        path = tmp_path / f"digits-{index}.wav"
        studio.render(Order(text=text, voice="swara"), path, lambda _: None)
        signal, rate = sf.read(path)
        assert rate == 22050 and len(signal) > rate and np.isfinite(signal).all()
        result = recognize(
            studio,
            path,
            Order(action="transcribe", source="a" * 32, language="bn"),
            lambda _: None,
            lambda: False,
        )
        spoken = " ".join(c["text"] for c in result)
        print(index, len(signal), spoken)
        assert unicodedata.normalize("NFC", expected) in unicodedata.normalize("NFC", spoken)


@pytest.mark.parametrize(
    ("source", "expected"),
    [
        ("পথ ৩কি.মি. লম্বা।", "পথ তিন কিলোমিটার লম্বা।"),
        ("ওজন ২.৫ কি.গ্রা. হবে।", "ওজন দুই দশমিক পাঁচ কিলোগ্রাম হবে।"),
        ("আজ ৫কে.জি চাল কিনেছি।", "আজ পাঁচ কিলোগ্রাম চাল কিনেছি।"),
        ("উচ্চতা ১০ সে.মি. হবে।", "উচ্চতা দশ সেন্টিমিটার হবে।"),
        ("বৃষ্টি ২৫মি.মি. হয়েছে।", "বৃষ্টি পঁচিশ মিলিমিটার হয়েছে।"),
        ("গতি ৬০কি.মি./ঘণ্টা।", "গতি ষাট কিলোমিটার প্রতি ঘণ্টা।"),
    ],
)
def test_dotted_measure_units_keep_offsets_and_sentence_boundaries(source, expected):
    from narration import pieces

    expected = unicodedata.normalize("NFC", expected)
    assert list(pieces(source, "bn")) == [("bn", expected, len(source))]
    full = source + "\r\nNext stop."
    assert list(pieces(full, "auto")) == [
        ("bn", expected, len(source)), ("en", "Next stop.", len(full))
    ]


def test_dotted_measures_do_not_rewrite_identifiers():
    from bangla_text import abbreviations

    for text in ["কি.মি.কোড", "চিহ্নকে.জি.", "ABকি.মি.", "কি.মি./নাম", "25 km."]:
        assert abbreviations(text) == text


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Bengali Zipformer packs",
)
def test_dotted_measure_inference(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    for index, (text, expected) in enumerate([
        ("ডা. রহমান প্রতিদিন ৩কি.মি. হাঁটেন।", "তিন কিলোমিটার"),
        ("আমি আজ ৫ কে.জি. চাল কিনেছি।", "পাঁচ কিলোগ্রাম"),
    ]):
        path = tmp_path / f"units-{index}.wav"
        studio.render(Order(text=text, voice="swara"), path, lambda _: None)
        signal, rate = sf.read(path)
        assert rate == 22050 and len(signal) > rate and np.isfinite(signal).all()
        result = recognize(studio, path, Order(action="transcribe", source="a" * 32, language="bn"),
                           lambda _: None, lambda: False)
        spoken = unicodedata.normalize("NFC", " ".join(c["text"] for c in result))
        print(index, len(signal), spoken)
        # Zipformer can split the Bengali compound for kilogram at its morpheme boundary.
        # The text preparation fixture still requires the standard joined spelling.
        words = spoken.replace("কিলো গ্রাম", "কিলোগ্রাম").split()
        assert any(words[i:i + 2] == expected.split() for i in range(len(words)))


def test_bengali_measure_boundaries_and_titles():
    from narration import pieces

    for text, expected in [
        ("ডা. রায় ৩কিমি. হাঁটেন।", "ডাক্তার রায় তিন কিলোমিটার হাঁটেন।"),
        ("গতি ৬০কিমি/ঘণ্টা।", "গতি ষাট কিলোমিটার প্রতি ঘণ্টা।"),
        ("ওজন ২.৫কেজি।", "ওজন দুই দশমিক পাঁচ কিলোগ্রাম।"),
        ("পরিমাণ ২০মি.লি.।", "পরিমাণ বিশ মিলিলিটার।"),
        ("“৪সেমি.” এবং (১মিমি.)", "“ চার সেন্টিমিটার” এবং ( এক মিলিমিটার)"),
        ("ওজন ৫ কেজি; এরপর ৩কেজি।", "ওজন পাঁচ কিলোগ্রাম; এরপর তিন কিলোগ্রাম।"),
    ]:
        assert list(pieces(text, "auto")) == [("bn", unicodedata.normalize("NFC", expected), len(text))]
    text = "Length 5 km.\r\nপথ ৫কিমি. লম্বা।"
    assert list(pieces(text, "auto")) == [
        ("en", "Length 5 km.", len("Length 5 km.")),
        ("bn", "পথ পাঁচ কিলোমিটার লম্বা।", len(text)),
    ]
    assert all("কিলোমিটার" not in part for _, part in chunks("রেকর্ড ৩কিমিতেই শেষ।", "bn"))
    assert all("ডাক্তার" not in part for _, part in chunks("কোড ৩ডা.।", "bn"))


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


@pytest.mark.parametrize(
    "text, expected",
    [
        ("১০.৫০ টাকা", "দশ টাকা পঞ্চাশ পয়সা"),
        ("0.05টাকা", "শূন্য টাকা পাঁচ পয়সা"),
        ("১,২৫,০০০.৫ টাকা", "এক লাখ পঁচিশ হাজার টাকা পঞ্চাশ পয়সা"),
        ("৳ ৫০০.০০ টাকা", "পাঁচশো টাকা"),
        ("-১২.০১ টাকা", "ঋণাত্মক বারো টাকা এক পয়সা"),
        ("১,০০০ টাকা", "এক হাজার টাকা"),
    ],
)
def test_bengali_currency_suffix_and_offsets(text, expected):
    from narration import pieces

    expected = unicodedata.normalize("NFC", expected)
    assert normalize(text) == expected
    line = "Total " + text + "।"
    assert list(pieces(line, "auto")) == [
        ("en", "Total", 5),
        ("bn", expected + " ।", len(line)),
    ]


@pytest.mark.parametrize(
    "text",
    ["০০২.৫০ টাকা", "১০.০৫০ টাকা", "৫.৫০ টাকার", "১২.৪৫\nটাকা", "#১২.৩৪ টাকা",
     "১০:৩০.৫০ টাকা", "১২,৩৪.৫০ টাকা", "A12.50 টাকা", "১২.৫০% টাকা"],
)
def test_currency_never_consumes_ambiguous_groups(text):
    assert "পয়সা" not in normalize(text)


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Bangla Zipformer",
)
@pytest.mark.parametrize(
    "value, spoken",
    [("১২৫.৫০", "একশো পঁচিশ"), ("225.50", "দুইশো পঁচিশ"), ("৫০০.৫০", "পাঁচশো"),
     ("৭০০.৫০", "সাতশো"), ("৩৬০.৫০", "তিনশো ষাট")],
)
def test_currency_synthesis_matches_explicit_words(tmp_path, value, spoken):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    amount = f"বইয়ের দাম {value} টাকা।"
    words = f"বইয়ের দাম {spoken} টাকা পঞ্চাশ পয়সা ।"
    assert list(chunks(amount, "bn")) == list(chunks(words, "bn"))
    path = tmp_path / "price.wav"
    studio.render(Order(text=amount, voice="swara"), path, lambda _: None)
    signal, rate = sf.read(path)
    assert rate == 22050 and np.isfinite(signal).all() and np.std(signal) > 0.005
    assert len(signal) > rate
    result = recognize(
        studio, path, Order(action="transcribe", source="a" * 32, language="bn"),
        lambda _: None, lambda: False,
    )
    transcript = " ".join(c["text"] for c in result)
    print(len(signal), transcript)
    expected = unicodedata.normalize("NFC", f"{spoken} টাকা পঞ্চাশ পয়সা")
    assert expected in unicodedata.normalize("NFC", transcript)
