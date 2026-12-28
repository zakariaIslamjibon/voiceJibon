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


@pytest.mark.parametrize(
    "text,expected",
    [
        ("১৩:০০", "দুপুর একটা"),
        ("১৪:৩০টায়", "দুপুর দুইটা ত্রিশ মিনিটে"),
        ("15:00", "বিকেল তিনটা"),
        ("বিকাল ১৭:০০টায়", "বিকাল পাঁচটায়"),
        ("সন্ধ্যা ১৮:১৫", "সন্ধ্যা ছয়টা পনেরো মিনিট"),
        ("১৯:১৫ মিনিটে", "সন্ধ্যা সাতটা পনেরো মিনিটে"),
        ("20:45-এর", "রাত আটটা পঁয়তাল্লিশ মিনিটের"),
        ("রাত ২১:১০টায়", "রাত নয়টা দশ মিনিটে"),
        ("২৩:৫৯", "রাত এগারোটা ঊনষাট মিনিট"),
        ("১২:০০", "বারোটা"),
        ("সকাল ৯:০০টায়", "সকাল নয়টায়"),
    ],
)
def test_spoken_24_hour_times_keep_bengali_endings_and_offsets(text, expected):
    from narration import pieces

    original = f"সভা {text} শুরু হবে।"
    spoken = unicodedata.normalize("NFC", f"সভা {expected} শুরু হবে।")
    for voice in ("bn", "auto"):
        assert list(pieces(original, voice)) == [("bn", spoken, len(original))]


def test_24_hour_interpretation_stays_in_bengali_clock_context():
    from narration import pieces

    for code in ("#14:30", "২১:৬০", "২৪:১০", "১৯:১২:০৩", "A17:45"):
        assert not any(word in normalize(code) for word in ("সন্ধ্যা", "রাত", "দুপুর", "বিকেল"))
    english = "The bus leaves at 14:30."
    assert list(pieces(english, "auto")) == [("en", english, len(english))]
    mixed = "The bus leaves at 14:30.\r\nট্রেন ১৭:০০টায় ছাড়বে।"
    spans = list(pieces(mixed, "auto"))
    assert spans[0] == ("en", english, len(english))
    assert "বিকেল" in spans[1][1] and spans[1][2] == len(mixed)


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


@pytest.mark.parametrize("number", [
    "০১০২ ৩৪৫ ৬৭৮৯", "0102-345-6789", "০১০২৩ ৪৫ ৬৭ ৮৯", "01023-45-67-89", "010২\t345 ৬৭৮৯",
    "+880 102 345 6789", "+৮৮০ ১০২৩ ৪৫ ৬৭ ৮৯", "(+৮৮০) ১০২-৩৪৫-৬৭৮৯",
])
def test_mobile_groups_keep_digits_language_and_original_positions(number):
    from narration import pieces

    canonical = "+৮৮০ ১০ ২৩৪৫ ৬৭৮৯" if "+" in number else "০১০২৩৪৫৬৭৮৯"
    assert normalize(number) == normalize(canonical)
    first = f"ফোন {number}।"
    script = first + "\r\nNext stop, Sylhet."
    assert list(pieces(script, "auto")) == [
        ("bn", normalize("ফোন " + canonical + "।"), len(first)),
        ("en", "Next stop, Sylhet.", len(script)),
    ]
    if number.isascii():
        mixed = f"Call {number} now, তারপর ফিরুন।"
        english = next(iter(pieces(mixed, "auto")))
        assert english[0] == "en" and english[2] == mixed.index(",") + 1
        assert "one zero two three four five six seven eight nine" in english[1]
        standalone = f"Call {number}"
        assert list(pieces(standalone, "auto")) == [("en", standalone, len(standalone))]


@pytest.mark.parametrize("text", [
    "0102 345 678", "0102 345 67890", "0102 345 6789 12", "0102 345 6789.50",
    "0102\r345 6789", "01023 45\n67 89", "01023-45-67-89-00", "01023 45 67 89%",
    "id-0102-345-6789", "01023-45-67-89x", "0202 345 6789", "0102/345/6789",
])
def test_partial_groups_are_not_mobile_spans(text):
    from bangla_text import READ_DIGITS

    assert not READ_DIGITS.search(text)


def test_digit_groups_require_an_explicit_label_or_a_complete_mobile():
    for value in ["পিন নম্বর: ৩৪৫৬", "পিন নম্বর ৩৪ ৫৬", "পিন নম্বর 34-৫৬"]:
        assert normalize(value) == "পিন নম্বর তিন চার পাঁচ ছয়"
    assert normalize("কোড: ১২৩ ৪৫৬") == "কোড এক দুই তিন চার পাঁচ ছয়"
    assert normalize("ওটিপি ০০০০-১২৩৪") == "ওটিপি শূন্য শূন্য শূন্য শূন্য এক দুই তিন চার"
    assert normalize("কোড 1,234") == "কোড এক হাজার দুইশ চৌত্রিশ"
    assert normalize("কোড ১২ ৩৪৫") == "কোড বারো তিনশ পঁয়তাল্লিশ"
    assert normalize("কোড 123 4567") == "কোড " + normalize("123 4567")
    assert normalize("কোড 010 2345 6789") == "কোড " + normalize("01023456789")
    assert normalize("পিন নম্বর\r\n৩৪ ৫৬") == "পিন নম্বর চৌত্রিশ ছাপ্পান্ন"
    assert normalize("কোড ১২:৩৪") == "কোড বারোটা চৌত্রিশ মিনিট"
    for spelling in ("010 2345 6789", "০১০-২৩৪৫-৬৭৮৯", "010 ২৩৪৫৬৭৮৯"):
        assert normalize(spelling) == normalize("০১০২৩৪৫৬৭৮৯")
    assert normalize("+880 10 2345 6789") == normalize("+৮৮০ ১০২৩ ৪৫৬ ৭৮৯")
    assert normalize("০১০ ২৩৪৫ ৬৭৮") != normalize("০১০২৩৪৫৬৭৮")


@pytest.mark.parametrize(("source", "expected"), [
    ("৩–৫ km", "তিন থেকে পাঁচ কিলোমিটার"),
    ("60–৮০km/h", "ষাট থেকে আশি কিলোমিটার প্রতি ঘণ্টা"),
    ("১.৫ – ২ kg", "এক দশমিক পাঁচ থেকে দুই কিলোগ্রাম"),
    ("৫–৬ kg-এর", "পাঁচ থেকে ছয় কিলোগ্রামের"),
    ("০–৫ সেকেন্ড", "শূন্য থেকে পাঁচ সেকেন্ড"),
    ("২৫–৩০ মিনিট", "পঁচিশ থেকে ত্রিশ মিনিট"),
    ("১,০০০\t– ১,৫০০ মিটার", "এক হাজার থেকে এক হাজার পাঁচশো মিটার"),
])
def test_shared_unit_range_preserves_positions(source, expected):
    from narration import pieces

    for left, right in [("", ""), ("(", ")"), ("“", "”")]:
        text = f"আজ {left}{source}{right} হবে।"
        control = f"আজ {left}{expected}{right} হবে।"
        for language in ["auto", "bn"]:
            actual = list(pieces(text, language))
            assert len(actual) == 1 and actual[0][0] == "bn" and actual[0][2] == len(text)
            assert actual[0][1].replace("( ", "(").replace("“ ", "“") == normalize(control)
    label = f"Time {source}, ready."
    assert list(pieces(label, "auto")) == [
        ("en", "Time", 4), ("bn", normalize(expected) + ",", label.index(", ready") + 1),
        ("en", "ready.", len(label)),
    ]


def test_small_word_keeps_two_stops_only_in_the_matching_word():
    import re

    from swara import _SMALL_WORD, word_symbols

    pattern = re.compile("tʃʰ|ʈʈ|.")
    word = "tʃʰˈoʈʈɔ"
    expected = ["tʃʰ", "ˈ", "o", "ʈ", "ʈ", "o"]
    sequence = f"{word} {word}, hˈɔʈʈɔɡˌol."
    assert list(word_symbols(pattern, sequence)) == expected + [" "] + expected + pattern.findall(", hˈɔʈʈɔɡˌol.")
    for sequence in [word + "ˌi", "x" + word, "tʃʰˈoʈo", "tʃʰˈoʈʈo", "tʃʰˈoʈʈa"]:
        assert list(word_symbols(pattern, sequence)) == pattern.findall(sequence)
    assert _SMALL_WORD.findall("ছোট্ট, ছোট্টই অছোট্ট ছোট্টো ছোট্টা ছোটো ‘ছোট্ট’।") == ["ছোট্ট", "ছোট্ট"]


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Bengali recognition packs",
)
def test_installed_small_word_retains_both_stops(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    model = studio.load("swara")
    ids, stress = next(model.encode("ছোট্ট"))
    stop = model.vocab["ʈ"]
    assert ids[3:6] == [stop, stop, model.vocab["o"]] and len(ids) == len(stress)
    assert next(model.encode("ছোট"))[0].count(stop) == 1
    assert next(model.encode("হট্টগোল"))[0].count(stop) == 1
    for source in ["এটা আমার ছোট্ট ঘর।", "আজ তোমাকে ছোট্ট একটা গল্প শোনাব।"]:
        for voice in ("swara", "swara_m"):
            order = Order(text=source, voice=voice)
            path = tmp_path / "word.wav"
            studio.render(order, path, lambda _: None)
            samples, rate = sf.read(path)
            assert order.text == source and rate == 22050 and 0.005 < samples.std() and abs(samples).max() < 1
            result = recognize(studio, path, Order(action="transcribe", source="a" * 32, language="bn"),
                               lambda _: None, lambda: False)
            assert "ছোট্ট" in " ".join(part["text"] for part in result).split()


def test_ranges_leave_english_and_ambiguous_inputs_alone():
    from narration import pieces

    for text in ["Drive 3–5 km.", "Weight (1.5 – 2 kg).", "3–5 km"]:
        for language in ("en", "auto"):
            assert list(pieces(text, language)) == [("en", text, len(text))]
    for value in ["3-5 km", "3–5", "A3–5 km", "#3–5 km", "2026-12-28", "OTP 12-34", "3–5 km.txt",
                  "3–5–7 kg", "03–05 km", "3–5.1234567 km", "3–\n5 km", "3–5 BDT", "3–5 মিনিটের",
                  "3–5 kg/box", "3–5 m", "3–5%", "৩–৫ কেজির", "“৩–৫ km)", "-3–5 km", "1,23–5 দিন"]:
        assert "থেকে" not in normalize(value)
        assert all("থেকে" not in p[1] for p in pieces("আজ " + value, "auto"))


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Bengali recognition packs",
)
def test_metric_symbols_match_explicit_model_input(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    model = studio.load("swara")
    for form in ["“৫ kg”", "(৫ kg)", "‘৫ kg’", '"৫ kg"', "'৫ kg'"]:
        phrase = list(chunks(f"আজ {form} চাল নিন।", "auto"))
        assert len(phrase) == 1 and phrase[0][0] == "bn"
        assert list(model.encode(phrase[0][1])) == list(model.encode("আজ পাঁচ কিলোগ্রাম চাল নিন।"))
    for source, explicit in [
        ("পাত্রে ২৫০ mL পানি আছে।", "পাত্রে দুইশো পঞ্চাশ মিলিলিটার পানি আছে।"),
        ("আজ ৩–৫ km হাঁটব।", "আজ তিন থেকে পাঁচ কিলোমিটার হাঁটব।"),
        ("সময় লাগবে ২৫–৩০ মিনিট।", "সময় লাগবে পঁচিশ থেকে ত্রিশ মিনিট।"),
        ("আজ ১,০০০ মিটারের পর ৫ km হাঁটব।", "আজ এক হাজার মিটারের পর পাঁচ কিলোমিটার হাঁটব।"),
        ("গতি ৮০ km/h রাখুন।", "গতি আশি কিলোমিটার প্রতি ঘণ্টা রাখুন।"),
        ("এখন ট্রেনের গতি ৮০ km/h হবে।", "এখন ট্রেনের গতি আশি কিলোমিটার প্রতি ঘণ্টা হবে।"),
        ("আজ সর্বোচ্চ গতি 80 km/h।", "আজ সর্বোচ্চ গতি আশি কিলোমিটার প্রতি ঘণ্টা।"),
        ("সেতুটি ৫২৫ মিটার লম্বা।", "সেতুটি পাঁচশো পঁচিশ মিটার লম্বা।"),
        ("পাত্র ২৫০ mL-এর।", "পাত্র দুইশো পঞ্চাশ মিলিলিটারের।"),
        ("আজ ৫ কেজির প্যাকেট নিন।", "আজ পাঁচ কিলোগ্রামের প্যাকেট নিন।"),
        ("গতি “৮০ km/h” রাখুন।", "গতি “ আশি কিলোমিটার প্রতি ঘণ্টা” রাখুন।"),
        ("পাত্র (২৫০ mL-এর)।", "পাত্র ( দুইশো পঞ্চাশ মিলিলিটারের)।"),
        ("আজ ২৫ % ছাড়।", "আজ পঁচিশ শতাংশ ছাড়।"),
        ("এবার ২.৫ % বেশি।", "এবার দুই দশমিক পাঁচ শতাংশ বেশি।"),
    ]:
        for route in ("auto", "bn"):
            assert list(chunks(source, route)) == [("bn", explicit)]
        assert list(model.encode(next(chunks(source, "auto"))[1])) == list(model.encode(explicit))
        for voice in ("swara", "swara_m"):
            path = tmp_path / "metric.wav"
            request = Order(text=source, voice=voice)
            studio.render(request, path, lambda _: None)
            audio, rate = sf.read(path)
            assert request.text == source and rate == 22050 and audio.std() > 0.005
            assert np.isfinite(audio).all() and np.max(np.abs(audio)) < 1
            result = recognize(
                studio, path, Order(action="transcribe", source="a" * 32, language="bn"),
                lambda _: None, lambda: False,
            )
            transcript = " ".join(c["text"] for c in result)
            print(voice, len(audio), transcript)
            if source.startswith("পাত্রে ২৫০"):
                assert "দুইশো পঞ্চাশ মিলিলিটার" in transcript
            if "km/h" in source:
                assert "আশি কিলোমিটার" in transcript.split("প্রতি")[0]
            if "৫২৫" in source:
                assert "পাঁচশো পঁচিশ মিটার" in transcript
            if "২৫ %" in source:
                assert "পঁচিশ শতাংশ" in transcript or "২৫ শতাংশ" in transcript
            if "২.৫ %" in source:
                assert "দুই দশমিক পাঁচ শতাংশ" in transcript


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Bengali recognition packs",
)
def test_local_grouped_identifier_readings(tmp_path):
    """Check exact digit sequences, independently of label recognition."""
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    for voice in ("swara", "swara_m"):
        for index, (source, expected) in enumerate([
            ("আমার পিন নম্বর ৩৪৫৬।", "তিন চার পাঁচ ছয়"),
            ("আমার কোড ২৩৪ ৫৬৭।", "দুই তিন চার পাঁচ ছয় সাত"),
            ("ফোন ০১০ ২৩৪৫ ৬৭৮৯।", "শূন্য এক শূন্য দুই তিন চার পাঁচ ছয় সাত আট নয়"),
            ("ফোন ০১০২ ৩৪৫ ৬৭৮৯।", "শূন্য এক শূন্য দুই তিন চার পাঁচ ছয় সাত আট নয়"),
            ("ফোন ০১০২৩-৪৫-৬৭-৮৯।", "শূন্য এক শূন্য দুই তিন চার পাঁচ ছয় সাত আট নয়"),
            ("ফোন +৮৮০ ১০ ২৩৪৫ ৬৭৮৯।", "আট আট শূন্য এক শূন্য দুই তিন চার পাঁচ ছয় সাত আট নয়"),
            ("ফোন (+৮৮০) ১০ ২৩৪৫ ৬৭৮৯।", "আট আট শূন্য এক শূন্য দুই তিন চার পাঁচ ছয় সাত আট নয়"),
            ("ফোন +880 (10) 2345-6789।", "আট আট শূন্য এক শূন্য দুই তিন চার পাঁচ ছয় সাত আট নয়"),
            ("ওটিপি ২৩-৪৫ দিন।", "দুই তিন চার পাঁচ"),
        ]):
            order = Order(voice=voice, text=source)
            path = tmp_path / f"{voice}-{index}.wav"
            studio.render(order, path, lambda _: None)
            samples, rate = sf.read(path, dtype="int16")
            assert order.text == source and rate == 22050 and samples.std() > 10
            assert np.max(np.abs(samples.astype(float))) < 32767
            result = recognize(
                studio, path, Order(action="transcribe", source="a" * 32, language="bn"),
                lambda _: None, lambda: False,
            )
            transcript = " ".join(c["text"] for c in result)
            print(voice, len(samples), transcript)
            assert unicodedata.normalize("NFC", expected) in unicodedata.normalize("NFC", transcript)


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


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Bengali recognition packs",
)
def test_bengali_timetable_inference(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    for text, expected in [
        ("আজ সভা ১৪:৩০টায় শুরু হবে।", "দুপুর দুইটা ত্রিশ মিনিটে"),
        ("ট্রেন ১৭:০০টায় ছাড়বে।", "বিকেল পাঁচটায়"),
        ("আজ ১৯:১৫ মিনিটে দেখা হবে।", "সন্ধ্যা সাতটা পনেরো মিনিটে"),
        ("২১:১০টায় বাড়ি ফিরবো।", "রাত নয়টা দশ মিনিটে"),
        ("আজ সকাল ৯টায় রওনা হব।", "সকাল নয়টায়"),
    ]:
        path = tmp_path / "timetable.wav"
        request = Order(text=text, voice="swara")
        studio.render(request, path, lambda _: None)
        signal, rate = sf.read(path)
        assert request.text == text and rate == 22050 and np.isfinite(signal).all()
        result = recognize(
            studio, path, Order(action="transcribe", source="a" * 32, language="bn"),
            lambda _: None, lambda: False,
        )
        transcript = " ".join(c["text"] for c in result)
        print(len(signal), transcript)
        assert unicodedata.normalize("NFC", expected) in unicodedata.normalize("NFC", transcript)


@pytest.mark.parametrize(
    ("value", "reading"),
    [
        ("৩২°C", "বত্রিশ ডিগ্রি সেলসিয়াস"),
        ("১০০°C", "একশো ডিগ্রি সেলসিয়াস"),
        ("32.5 ° C", "বত্রিশ দশমিক পাঁচ ডিগ্রি সেলসিয়াস"),
        ("-৫℃", "ঋণাত্মক পাঁচ ডিগ্রি সেলসিয়াস"),
        ("৯৮.৬ °F", "আটানব্বই দশমিক ছয় ডিগ্রি ফারেনহাইট"),
        ("০℉", "শূন্য ডিগ্রি ফারেনহাইট"),
    ],
)
def test_temperature_units_and_offsets(value, reading):
    from narration import pieces

    text = f"আজ তাপমাত্রা {value}।"
    expected = unicodedata.normalize("NFC", f"আজ তাপমাত্রা {reading}।")
    for voice in ("bn", "auto"):
        assert list(pieces(text, voice)) == [("bn", expected, len(text))]


def test_temperature_does_not_hide_unknown_units_or_change_english():
    from catalog import Problem
    from narration import pieces

    for value in ("৩২°", "A10°C", "#10°C", "১০°C2", "২°C/min", "৫°K", "১.২.৩°C"):
        assert "ডিগ্রি" not in normalize(value)
    for value in ("সকাল ১০°K", "Meter 32°C", "আজ ৩২°Celsius"):
        with pytest.raises(Problem):
            list(pieces(value, "bn"))
    english = "Today it is 72 °F."
    mixed = english + "\nতাপমাত্রা ৩২°C।"
    spans = list(pieces(mixed, "auto"))
    assert spans[0] == ("en", english, len(english))
    assert spans[1][0] == "bn" and "ডিগ্রি" in spans[1][1] and spans[1][2] == len(mixed)


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Bengali recognition packs",
)
def test_bengali_temperature_inference(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    model = studio.load("swara")
    for text, prefix, unit in [
        ("আজ ঢাকায় তাপমাত্রা ৩২°C।", "বত্রিশ ডিগ্রি", "সেলসিয়াস"),
        ("আজ তাপমাত্রা ২৮.৫ °C।", "আটাশ দশমিক পাঁচ ডিগ্রি", "সেলসিয়াস"),
        ("আজ তাপমাত্রা ১০০°C।", "একশো ডিগ্রি", "সেলসিয়াস"),
        ("শরীরের তাপমাত্রা ৯৮.৬°F।", "আটানব্বই দশমিক ছয় ডিগ্রি", "ফারেনহাইট"),
    ]:
        # Compare the complete spoken unit and the actual model token/stress input
        # with written Bengali, independently of stochastic synthesis and recognition.
        words = f"{prefix} {unit}"
        explicit = text[:text.index("তাপমাত্রা")] + f"তাপমাত্রা {words}।"
        [(lang, reading)] = chunks(text, "bn")
        assert lang == "bn" and reading == unicodedata.normalize("NFC", explicit)
        assert list(model.encode(reading)) == list(model.encode(explicit))
        for voice in ("swara", "swara_m"):
            path = tmp_path / "temperature.wav"
            request = Order(text=text, voice=voice)
            studio.render(request, path, lambda _: None)
            signal, rate = sf.read(path)
            assert request.text == text and rate == 22050 and np.isfinite(signal).all()
            assert np.std(signal) > 0.005 and np.max(np.abs(signal)) < 1
            result = recognize(
                studio, path, Order(action="transcribe", source="a" * 32, language="bn"),
                lambda _: None, lambda: False,
            )
            transcript = " ".join(c["text"] for c in result)
            heard = unicodedata.normalize("NFC", transcript)
            complete = unicodedata.normalize("NFC", words) in heard
            print(voice, len(signal), "full unit", complete, transcript)
            assert unicodedata.normalize("NFC", prefix) in heard
            if unit == "সেলসিয়াস":
                assert complete
            # Keep reporting the exact Fahrenheit spelling separately.
            else:
                assert "ফারেন" in heard


@pytest.mark.parametrize("amount", ["1,250.50", "২৫.৫০", "1,00,000", "-২২৫.৫০", "0.05", "৯৯.৫"])
def test_iso_taka_context_and_original_positions(amount):
    from narration import pieces

    control = normalize("৳" + amount)
    for form in [f"BDT {amount}", f"{amount} BDT", f"BDT\t{amount} টাকা"]:
        assert normalize(form) == control
        draft = f"চায়ের দাম {form} আজ।"
        spoken = unicodedata.normalize("NFC", f"চায়ের দাম {control} আজ।")
        for voice in ["bn", "auto"]:
            assert list(pieces(draft, voice)) == [("bn", spoken, len(draft))]
    assert normalize("BDT ২৫ টাকা").count("টাকা") == 1


@pytest.mark.parametrize("left,right", [("(", ")"), ("“", "”"), ("‘", "’"), ('"', '"'), ("'", "'")])
def test_paired_bdt_keeps_currency_context(left, right):
    from narration import pieces

    for value in ["BDT ২৫.৫০", "২৫.৫০ BDT", "BDT\t২৫.৫০ টাকা"]:
        form = left + value + right
        expected = normalize(left + "৳২৫.৫০" + right)
        assert normalize(form) == expected
        draft = f"আজ {form} তারপর"
        for language in ["bn", "auto"]:
            assert list(pieces(draft, language)) == [("bn", f"আজ {expected} তারপর", len(draft))]
        mixed = f"Price {form}, ready."
        assert list(pieces(mixed, "auto")) == [
            ("en", "Price", 5), ("bn", expected + ",", mixed.index(",") + 1),
            ("en", "ready.", len(mixed)),
        ]
    english = f"Total {left}BDT 25.50{right}."
    assert list(pieces(english, "auto")) == [("en", english, len(english))]
    assert normalize(f"{left}1,00,000.05 BDT{right}") == normalize(f"{left}৳1,00,000.05{right}")


def test_iso_taka_respects_english_amounts_and_bad_groups():
    from catalog import Problem
    from narration import pieces

    for text in ["Price BDT 125.50 today.", "Total 123 BDT."]:
        assert list(pieces(text, "auto")) == [("en", text, len(text))]
    for form in ["BDT ১২৫.৫০", "১২৫.৫০ BDT"]:
        text = f"Price {form} আজ।"
        assert list(pieces(text, "auto")) == [
            ("en", "Price", 5), ("bn", normalize("৳১২৫.৫০") + " আজ।", len(text)),
        ]
    for bad in ["BDT 01.25", "BDT 10.123", "bdt 50", "XBDT 10", "BDT 1,25", "1,00 BDT",
                "BDT\n25", "BDT 25.txt", "৫ BDT.csv", "A125 BDT", "BDT125", "BDT ২%",
                "“BDT 25)", "(BDT 25", "((BDT 25))", "(25 BDT).txt", "‘BDT\n২৫’",
                "A(BDT 25)", "(25 BDT)-id", "(BDT 25.125)", "‘12 BDT”"]:
        with pytest.raises(Problem):
            list(pieces("আজ " + bad, "bn"))


def test_genitive_boundary_preserves_the_manuscript_and_other_ya_words():
    from narration import pieces
    from swara import phonetic_text

    for stem in "চমপগ":
        word = stem + "া\u09af\u09bcের"
        composed = stem + "া\u09dfের"
        assert phonetic_text(word) == phonetic_text(composed) == composed
        for spelling in (word, composed):
            draft = f"Check {spelling} দাম।"
            assert list(pieces(draft, "auto")) == [
                ("en", "Check", 5), ("bn", word + " দাম।", len(draft)),
            ]
        for other in ["আ" + word, word + "ও", word + "2", "a" + word]:
            assert phonetic_text(other) == other
    for source in ["হয়েছে", "সময়", "দেয়", "খেয়েছি", "বইয়ের", "ছায়ায়", "চার"]:
        text = unicodedata.normalize("NFC", source)
        assert phonetic_text(text) == text


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Bengali recognition packs",
)
def test_installed_genitive_words_remain_distinct(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    model = studio.load("swara")
    for index, (source, word) in enumerate([
        ("এক কাপ চায়ের দাম কত?", "চায়ের"),
        ("চায়ের দাম BDT ২৫.৫০।", "চায়ের"),
        ("চায়ের দাম 25.50 BDT।", "চায়ের"),
        ("আজ মায়ের সঙ্গে দেখা হবে।", "মায়ের"),
        ("আমার পায়ের ব্যথা কমেছে।", "পায়ের"),
        ("আমি গায়ের রং নিয়ে কথা বলছি।", "গায়ের"),
    ]):
        word = unicodedata.normalize("NFC", word)
        assert next(model.encode(word))[0] != next(model.encode(word[0] + "ার"))[0]
        for voice in ("swara", "swara_m"):
            path = tmp_path / f"{voice}-{index}.wav"
            order = Order(voice=voice, text=source)
            studio.render(order, path, lambda _: None)
            signal, rate = sf.read(path)
            assert order.text == source and rate == 22050 and np.isfinite(signal).all() and signal.std() > 0.005
            result = recognize(
                studio, path, Order(action="transcribe", source="a" * 32, language="bn"),
                lambda _: None, lambda: False,
            )
            transcript = unicodedata.normalize("NFC", " ".join(c["text"] for c in result))
            print(voice, len(signal), transcript)
            assert word in transcript.rstrip("।.?").split()
            if "BDT" in source:
                assert list(chunks(source, "bn")) == list(chunks("চায়ের দাম ৳২৫.৫০।", "bn"))
                assert unicodedata.normalize("NFC", "পঁচিশ টাকা পঞ্চাশ পয়সা") in transcript


def test_rra_vowels_only_change_the_phonetic_copy():
    from narration import pieces
    from swara import phonetic_text

    for mark in "ািীুূৃেৈোৌ":
        separate = "প\u09a1\u09bc" + mark
        single = "প\u09dc" + mark
        assert phonetic_text(separate) == phonetic_text(single) == single
    for word in ["ছাড়", "ছাড়বে", "সময়", "হয়েছে", "গাঢ়ে", "বড়ই", "কোড", "ডাক্তার"]:
        decomposed = unicodedata.normalize("NFC", word)
        assert phonetic_text(decomposed) == decomposed
    for spelling in ["বা\u09a1\u09bcি", "বা\u09dcি"]:
        draft = f"আজ {spelling} যাব tomorrow."
        assert list(pieces(draft, "auto")) == [
            ("bn", unicodedata.normalize("NFC", "আজ বাড়ি যাব"), draft.index(" tomorrow")),
            ("en", "tomorrow.", len(draft)),
        ]


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Bengali recognition packs",
)
def test_installed_rra_vowels_survive_bengali_synthesis(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    model = studio.load("swara")
    # Verify the actual final vowel, including the difference between e and ei.
    for word, ending in [("ছাড়", []), ("ছাড়ে", ["e"]), ("ছাড়ো", ["o"]),
                         ("ছাড়া", ["a"]), ("ছাড়েই", ["e", "i"])]:
        ids, _ = next(model.encode(unicodedata.normalize("NFC", word)))
        assert ids[ids.index(model.vocab["r."]) + 1:] == [
            model.vocab[phone] for phone in [*ending, ".", "<eos>"]
        ]
    # Zipformer varies between ছাড়ে and ছাড়েই in this exact phrase.
    # Check the phrase-level input here and use two independent acoustic controls below.
    ids, _ = next(model.encode(unicodedata.normalize("NFC", "আজ অনেক ছাড়ে কিনেছি।")))
    start = ids.index(model.vocab["r."])
    assert ids[start + 1:start + 3] == [model.vocab["e"], model.vocab["<sp>"]]
    for voice in ("swara", "swara_m"):
        for i, (text, expected) in enumerate([
            ("একটু দাঁড়ান।", "দাঁড়ান"),
            ("এই চিঠি পড়ুন।", "পড়ুন"),
            ("দশ টাকা ছাড়ে পাওয়া যায়।", "ছাড়ে"),
            ("আজ বইমেলায় ২৫ % ছাড়ে বই পাওয়া যাচ্ছে।", "ছাড়ে"),
        ]):
            path = tmp_path / f"{voice}-{i}.wav"
            order = Order(voice=voice, text=text)
            studio.render(order, path, lambda _: None)
            signal, rate = sf.read(path)
            assert order.text == text and rate == 22050 and np.isfinite(signal).all() and signal.std() > 0.005
            result = recognize(
                studio, path, Order(action="transcribe", source="a" * 32, language="bn"),
                lambda _: None, lambda: False,
            )
            transcript = unicodedata.normalize("NFC", " ".join(c["text"] for c in result))
            print(voice, len(signal), transcript)
            assert unicodedata.normalize("NFC", expected) in transcript.rstrip("।.").split()


def test_eighty_speed_join_stays_inside_the_bengali_phonemizer():
    from narration import pieces
    from swara import phonetic_text

    value = "আশি কিলোমিটার প্রতি ঘণ্টা"
    for short in ("৮০ km/h", "80km/h", "৮০ কিমি/ঘণ্টা"):
        draft = f"Traffic update গতি {short} রাখুন।"
        assert list(pieces(draft, "auto")) == [
            ("en", "Traffic update", len("Traffic update")),
            ("bn", "গতি " + value + " রাখুন।", len(draft)),
        ]
    assert phonetic_text("গতি " + value + "।") == "গতি আশি-কিলোমিটার প্রতি ঘণ্টা."
    for unchanged in ["আশি কিলোমিটার", "আশি কিলোগ্রাম", "ঊন" + value,
                      "প্রায়" + value, value + "য়", "আশি\nকিলোমিটার প্রতি ঘণ্টা"]:
        assert phonetic_text(unchanged) == unchanged


def test_swara_preserves_celsius_vowel_only_in_standalone_units():
    from swara import phonetic_text

    for unit in ("সেলসিয়াস", "সেলসিয়াস"):
        assert phonetic_text(f"ডিগ্রি {unit}।") == "ডিগ্রি সেলসিআস."
        assert phonetic_text(f"{unit} থাকবে") == "সেলসিআস থাকবে"
        for token in (unit + "ে", "a" + unit, unit + "1", "অ" + unit):
            assert phonetic_text(token) == token


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Bengali recognition packs",
)
def test_bengali_name_title_inference(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    for text in ["আজ মো. করিম ঢাকায় যাবেন।", "জনাব মো. হাসান খুলনায় থাকেন।"]:
        written = text.replace("মো.", "মোহাম্মদ")
        assert list(chunks(text, "bn")) == list(chunks(written, "bn"))
        for voice in ("swara", "swara_m"):
            path = tmp_path / "name.wav"
            request = Order(text=text, voice=voice, pause=420)
            studio.render(request, path, lambda _: None)
            signal, rate = sf.read(path)
            assert request.text == text and rate == 22050 and np.isfinite(signal).all()
            assert np.std(signal) > 0.005 and np.max(np.abs(signal)) < 1
            edges = np.diff(np.r_[0, signal == 0, 0])
            gaps = np.flatnonzero(edges < 0) - np.flatnonzero(edges > 0)
            assert not np.any(gaps >= rate * 420 // 1000)
            result = recognize(
                studio, path, Order(action="transcribe", source="a" * 32, language="bn"),
                lambda _: None, lambda: False,
            )
            transcript = " ".join(c["text"] for c in result)
            print(voice, len(signal), transcript)
            assert "মোহাম্মদ" in transcript


@pytest.mark.parametrize(
    ("value", "expected"),
    [
        ("১০০ জন", "একশো জন"),
        ("100টি", "একশোটি"),
        ("২০০জন", "দুইশোজন"),
        ("৩০০টি", "তিনশোটি"),
        ("৫০০ মিটার", "পাঁচশো মিটার"),
        ("৭০০ কেজি", "সাতশো কিলোগ্রাম"),
        ("১,৫০০ জন", "এক হাজার পাঁচশো জন"),
        ("100.5 মি.লি.", "একশো দশমিক পাঁচ মিলিলিটার"),
        ("১০১ জন", "একশ এক জন"),
        ("কোড ১০০", "কোড এক শূন্য শূন্য"),
        ("০১০০", "শূন্য এক শূন্য শূন্য"),
    ],
)
def test_bengali_full_hundreds_and_identifiers(value, expected):
    from narration import pieces

    text = f"পরিমাণ {value}"
    for voice in ("bn", "auto"):
        assert list(pieces(text, voice)) == [("bn", f"পরিমাণ {expected}", len(text))]
    english = "There are 100 books."
    assert list(pieces(english, "auto")) == [("en", english, len(english))]


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Bengali recognition packs",
)
def test_bengali_hundreds_inference(tmp_path):
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    # The recognizer may write the number in words or digits.
    for text, readings in [
        ("আমি 100 মিটার হেঁটেছি।", ("একশো মিটার", "একশ মিটার", "১০০ মিটার")),
        ("তারা ১০০টি বই কিনেছে।", ("একশোটি", "একশটি", "১০০টি")),
        ("আজ ২০০ জন যাত্রী এসেছেন।", ("দুইশো", "দুইশ", "২০০")),
        ("দূরত্ব ৫০০ মিটার।", ("পাঁচশো", "পাঁচশ", "৫০০")),
        ("গ্রামে ১,৫০০ জন মানুষ আছেন।", ("এক হাজার পাঁচশ", "১,৫০০", "১৫০০")),
    ]:
        for voice in ("swara", "swara_m"):
            path = tmp_path / "hundreds.wav"
            request = Order(text=text, voice=voice)
            studio.render(request, path, lambda _: None)
            signal, rate = sf.read(path)
            assert request.text == text and rate == 22050 and np.isfinite(signal).all()
            assert np.std(signal) > 0.005 and np.max(np.abs(signal)) < 1
            result = recognize(
                studio, path, Order(action="transcribe", source="a" * 32, language="bn"),
                lambda _: None, lambda: False,
            )
            transcript = " ".join(c["text"] for c in result)
            print(voice, len(signal), transcript)
            assert any(reading in transcript for reading in readings)


@pytest.mark.skipif(
    os.getenv("VJ_SWARA_TESTS") != "1" or not os.getenv("VJ_MODELS"),
    reason="Requires local Tiny Swara and Bengali recognition packs",
)
def test_titled_bengali_initials_keep_true_breaks(tmp_path):
    """Check model timing separately from the automatic transcript of the name."""
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    cases = [
        ("আজ ডা. আর. এস. আহমেদ আসবেন।", []),
        ("ড. এ.কে.এম. নাসির বক্তব্য দেবেন। সবাই শুনবেন।", [9261]),
        ("জনাব এম. আর. হক এসেছেন।\rএখন সভা শুরু হবে।", [11686]),
    ]
    for index, (text, gaps) in enumerate(cases):
        for voice in ("swara", "swara_m"):
            path = tmp_path / f"initials-{voice}-{index}.wav"
            request = Order(text=text, voice=voice, pause=420, paragraph_pause=530)
            studio.render(request, path, lambda _: None)
            samples, rate = sf.read(path, dtype="int16")
            assert request.text == text and rate == 22050 and len(samples) > rate
            assert samples.std() > 10 and np.max(np.abs(samples.astype(float))) < 32767
            edges = np.diff(np.r_[0, samples == 0, 0])
            spans = np.flatnonzero(edges < 0) - np.flatnonzero(edges > 0)
            actual = spans[spans > 3000].tolist()
            result = recognize(
                studio, path, Order(action="transcribe", source="a" * 32, language="bn"),
                lambda _: None, lambda: False,
            )
            print(index, voice, len(samples), actual, " ".join(c["text"] for c in result))
            assert actual == gaps
