"""Fast segmentation fixtures and opt-in mixed-voice cancellation checks."""

import os
import time
import tracemalloc
from pathlib import Path

import psutil
import pytest
import soundfile as sf
from fastapi.testclient import TestClient
from narration import pieces, sentence_pieces
from server import create


@pytest.mark.parametrize("break_text", ["। ", "! ", "? ", "\r", "\n", "\r\n", "\r\r"])
def test_pause_groups_follow_sentences_instead_of_model_chunks(break_text):
    first = "ডা. করিম " + "শব্দ " * 110 + "Windows 11-এ কাজ করেন"
    second = "Dr. Ray আজ আসবেন।"
    text = first + break_text + second
    spans = list(sentence_pieces(text, "auto"))
    assert len(spans) > 5
    assert len({segment[3] for segment in spans}) == 2
    assert spans[-1][2] == len(text)
    assert all(
        (end <= len(first) + len(break_text)) == (start == 0)
        for _, _, end, start in spans
    )
    assert list(pieces(text, "auto")) == [s[:3] for s in spans]


@pytest.mark.parametrize(
    "first,second",
    [
        ("আজ সকাল।", "কাল বিকেল।"),
        ("আজ সকাল।", "We are here."),
        ("“আজ সকাল।”", " কাল বিকেল।"),
        ("“আজ সকাল।”", "“কী সুন্দর!”"),
        ("তুমি কেমন আছ?", "আমি ভালো আছি।"),
        ("এখানে আসো!", "Come here."),
        ("তিনি বললেন, ‘কাল আসব।’", "\r\nআবার দেখা হবে।"),
        ("ধরো (ভালো হবে।)", "এখন যাও।"),
        ("“Take your time.”", " আমরা অপেক্ষা করছি।"),
        ('"Take your time."', "আমরা আছি।"),
        ("(The train is here.)", "\r\nএখন যান।"),
        ("‘We paid 25.50.’", " এবার চলো।"),
        ("[“Please check.”]", " তারপর বলুন।"),
    ],
)
def test_bengali_joined_dialogue_keeps_original_sentence_ends(first, second):
    script = first + second
    chunks = list(sentence_pieces(script, "auto"))
    assert len(chunks) == 2
    assert chunks[0][2:] == (len(first), 0)
    assert chunks[1][2] == len(script) and chunks[1][3] >= len(first)
    assert chunks[0][1].endswith(first[-1])


def test_no_extra_stops_inside_codes_titles_or_language_switches():
    for text in ["Path?item=4.5", "ডা. কবির ২.৫ কিমি. হাঁটেন।", "নদী Windows থেকে দেখা যায়।", "Really?!"]:
        assert len({part[3] for part in sentence_pieces(text, "auto")}) == 1


@pytest.mark.parametrize("text", [
    "“Dr.” Roy আজ আসবেন।", "“ডা.” করিম আসবেন।", "“Mr.” Ray ফোন করবেন।",
    "দূরত্ব “৫ কিমি.” এবং সময় ২ ঘণ্টা।", "Use “file.2” for code 1.5 today.",
])
def test_quoted_abbreviations_do_not_add_a_gap(text):
    assert len({p[3] for p in sentence_pieces(text, "auto")}) == 1


def test_progress_counts_original_offsets():
    script = "ডা. রহমান ২৫.৫ কিমি. হেঁটেছেন। Dr. Lee ran. আজ ২৫ টাকা।"
    parts = list(pieces(script, "auto"))
    assert [lang for lang, _, _ in parts] == ["bn", "en", "bn"]
    assert (
        parts[0][2] == script.index("।") + 1 and parts[1][2] == script.index("ran.") + 4
    )
    assert "দশমিক" in parts[0][1] and parts[1][1] == "Doctor Lee ran."
    assert parts[-1][2] == len(script)
    text = "১০০০০০০ " * 1000
    parts = list(pieces(text, "bn"))
    offsets = [p[2] for p in parts]
    assert offsets == sorted(offsets) and offsets[-1] == len(text.rstrip())
    assert 0.4 < offsets[len(parts) // 2] / len(text) < 0.6
    assert all(0 < len(t) <= 210 for _, t, _ in parts)
    assert all(len(t) <= 210 for _, t, _ in pieces("a" * 1503, "en"))
    assert " ".join(t for _, t, _ in pieces("২" * 211 + "৩।", "bn")).endswith(
        "দুই তিন ।"
    )


def test_first_phrase_memory():
    # The caller already owns the script. Measure extra allocations to first yield.
    script = "The small ferry. আজ আমি ২৫ টাকা। " * 50000
    own = not tracemalloc.is_tracing()
    if own:
        tracemalloc.start()
    try:
        first = next(pieces(script, "auto"))
        if own:
            assert tracemalloc.get_traced_memory()[1] < 512 * 1024
        assert first[:2] == ("en", "The small ferry.")
    finally:
        if own:
            tracemalloc.stop()


@pytest.mark.skipif(
    os.getenv("VJ_ROUNDTRIP") != "1" or not os.getenv("VJ_MODELS"),
    reason="Authorized noncommercial Piper and MMS checks",
)
def test_cancel_during_audio_and_recover(tmp_path):
    text = "The small ferry crossed the river. আজ আমি ২৫ টাকা দিয়ে একটি বই কিনেছি। "
    with TestClient(
        create(tmp_path, "test", Path(os.environ["VJ_MODELS"])),
        headers={"Authorization": "Bearer test"},
    ) as api:
        process = psutil.Process()
        for repeats in (460, 6):
            start = time.monotonic()
            task = (
                api.post(
                    "/v1/jobs",
                    json={
                        "text": text * repeats,
                        "voice": "auto",
                        "noncommercial": True,
                    },
                )
                .raise_for_status()
                .json()
            )
            route = "/v1/jobs/" + task["id"]
            partial = tmp_path / "audio" / (task["id"] + ".partial")
            final = partial.with_suffix(".wav")
            cancelled_at = None
            rss = 0
            progress = []
            while time.monotonic() - start < 180:
                rss = max(rss, process.memory_info().rss)
                task = api.get(route).raise_for_status().json()
                progress.append(task["progress"])
                if task["state"] not in ("queued", "running"):
                    break
                if (
                    repeats == 460
                    and not cancelled_at
                    and partial.exists()
                    and partial.stat().st_size > 160000
                ):
                    cancelled_at = time.monotonic()
                    api.delete(route).raise_for_status()
                time.sleep(0.04)
            now = time.monotonic()
            print(
                "characters",
                len(text) * repeats,
                "peak RSS",
                rss,
                "elapsed",
                round(now - start, 3),
            )
            assert progress == sorted(progress)
            assert not partial.exists()
            if repeats == 460:
                assert (
                    cancelled_at and task["state"] == "cancelled" and not final.exists()
                )
                print("cancel seconds", round(now - cancelled_at, 3))
            else:
                assert task["state"] == "done" and progress[-1] == 100
                assert any(0 < p < 98 for p in progress)
                assert sf.info(final).duration > 10
                print("recovered duration", sf.info(final).duration)


@pytest.mark.parametrize("title", ["মো. ", "মো.\t", "মো.  ", "মোঃ "])
def test_bengali_name_title_stays_in_one_sentence(title):
    before = f"ডা. {title}করিম আসবেন।"
    text = before + " We are waiting."
    for voice in ("bn", "auto"):
        assert list(sentence_pieces(before, voice)) == [
            ("bn", "ডাক্তার মোহাম্মদ করিম আসবেন।", len(before), 0)
        ]
    assert list(sentence_pieces(text, "auto")) == [
        ("bn", "ডাক্তার মোহাম্মদ করিম আসবেন।", len(before), 0),
        ("en", "We are waiting.", len(text), len(before)),
    ]


def test_dotted_name_prefix_respects_identifiers_and_paragraphs():
    for text in ["ডেমো. করিম", "নাম.মো. করিম", "#মো. করিম", "মো. ১২", "মো."]:
        assert all("মোহাম্মদ" not in phrase for _, phrase, _ in pieces(text, "bn"))
    script = "মো.\r\nকরিম আসবেন।"
    spans = list(sentence_pieces(script, "auto"))
    assert len(spans) == 2 and spans[0][1] == "মো." and spans[-1][2] == len(script)


@pytest.mark.parametrize(
    ("label", "amount", "unit", "spoken"),
    [
        ("Weight", "5.5", "কেজি", "পাঁচ দশমিক পাঁচ কিলোগ্রাম"),
        ("Distance", "100", "কিমি", "একশো কিলোমিটার"),
        ("Length", "500", "মিটার", "পাঁচশো মিটার"),
        ("Volume", "200", "মি.লি.", "দুইশো মিলিলিটার"),
        ("Height", "10", "সেমি", "দশ সেন্টিমিটার"),
        ("Weight", "5.5", "কেজির", "পাঁচ দশমিক পাঁচ কিলোগ্রামের"),
        ("Length", "10", "কিমিতে", "দশ কিলোমিটারে"),
        ("Width", "৩", "সেমির", "তিন সেন্টিমিটারের"),
        ("Depth", "৩০", "মিমিতে", "ত্রিশ মিলিমিটারে"),
        ("Limit", "5", "kg-এর", "পাঁচ কিলোগ্রামের"),
        ("Distance", "10", "km-এ", "দশ কিলোমিটারে"),
        ("Volume", "২৫০", "mL-এর", "দুইশো পঞ্চাশ মিলিলিটারের"),
    ],
)
def test_mixed_measure_follows_its_unit(label, amount, unit, spoken):
    for space in (" ", "\t", ""):
        text = f"{label} {amount}{space}{unit}।"
        assert list(sentence_pieces(text, "auto")) == [
            ("en", label, len(label), 0),
            ("bn", spoken + "।", len(text), 0),
        ]


def test_mixed_measure_respects_words_codes_and_lines():
    for head, tail in [
        ("Order 12", " বই।"), ("Weight 5.5", " কেজিরও।"),
        ("Code #100", " মিটার।"), ("Distance 100", "\r\nকিমি।"),
        ("Windows 11", "-এ কাজ করি।"),
    ]:
        assert next(pieces(head + tail, "auto")) == ("en", head, len(head))
    plain = "Weight 5.5 kg."
    assert list(pieces(plain, "auto")) == [("en", plain, len(plain))]


@pytest.mark.parametrize("source, reading", [
    ("1,200 কেজি", "এক হাজার দুইশো কিলোগ্রাম"),
    ("1,234 কেজির দাম", "এক হাজার দুইশো চৌত্রিশ কিলোগ্রামের দাম"),
    ("1,234 kg-এর দাম", "এক হাজার দুইশো চৌত্রিশ কিলোগ্রামের দাম"),
    ("1,23,456 মিটার", "এক লাখ তেইশ হাজার চারশো ছাপ্পান্ন মিটার"),
    ("১২,৩৪,৫৬৭ গ্রাম", "বারো লাখ চৌত্রিশ হাজার পাঁচশো সাতষট্টি গ্রাম"),
    ("1,00,০০০.৫০\tকিমি", "এক লাখ দশমিক পাঁচ শূন্য কিলোমিটার"),
    ("-2,000.5 লিটার", "ঋণাত্মক দুই হাজার দশমিক পাঁচ লিটার"),
    ("“1,200 কেজি”", "“ এক হাজার দুইশো কিলোগ্রাম”"),
    ("(3,000 গ্রাম)", "( তিন হাজার গ্রাম)"),
])
def test_grouped_measure_and_unit_share_one_voice(source, reading):
    text = f"আজ Total {source} shipped."
    result = list(sentence_pieces(text, "auto"))
    assert result == [
        ("bn", "আজ", 2, 0),
        ("en", "Total", len("আজ Total"), 0),
        ("bn", reading, text.index(" shipped"), 0),
        ("en", "shipped.", len(text), 0),
    ]


def test_grouped_measure_does_not_take_a_partial_number_or_an_identifier():
    for amount in ["#1,234", "01,234", "A1,234", "12,34", "1,234,56", "4/1,000", "1,234.1234567"]:
        head = f"Check {amount}"
        assert next(pieces(head + " মিটার।", "auto")) == ("en", head, len(head))
    for tail in [" books.", " কেজিরই দাম।", "\r\nমিটার।", " কেজিA", " বই।"]:
        assert next(pieces("Total 1,234" + tail, "auto"))[1].startswith("Total 1,234")
    assert list(pieces("Call 010 2345 6789.", "auto")) == [("en", "Call 010 2345 6789.", 19)]


@pytest.mark.parametrize("value, spoken", [
    ("১,২০০ kg", "এক হাজার দুইশো কিলোগ্রাম"),
    ("৭০kg", "সত্তর কিলোগ্রাম"),
    ("80 km/h", "আশি কিলোমিটার প্রতি ঘণ্টা"),
    ("12.5 km", "বারো দশমিক পাঁচ কিলোমিটার"),
    ("১০cm", "দশ সেন্টিমিটার"),
    ("4.25 mm", "চার দশমিক দুই পাঁচ মিলিমিটার"),
    ("২৫০ mL", "দুইশো পঞ্চাশ মিলিলিটার"),
    ("250ml", "দুইশো পঞ্চাশ মিলিলিটার"),
])
def test_metric_symbols_in_bengali_do_not_switch_speaker(value, spoken):
    script = "আজ " + value + " হবে।"
    for voice in ("auto", "bn"):
        assert list(pieces(script, voice)) == [("bn", f"আজ {spoken} হবে।", len(script))]


@pytest.mark.parametrize("unit", ["মিটার", "কিলোগ্রাম", "কিলোমিটার", "মিলিলিটার", "গ্রাম"])
def test_full_measure_endings_keep_number_and_unit_together(unit):
    for suffix in ["ে", "ের"]:
        script = f"Length 1,250 {unit}{suffix} পরে।"
        assert list(pieces(script, "auto")) == [
            ("en", "Length", 6),
            ("bn", f"এক হাজার দুইশো পঞ্চাশ {unit}{suffix} পরে।", len(script)),
        ]


@pytest.mark.parametrize("left,right", [("(", ")"), ("“", "”"), ("‘", "’"), ('"', '"'), ("'", "'")])
def test_metric_wrappers_preserve_context_and_script_positions(left, right):
    value = left + "৫ kg" + right
    bengali = f"আজ {value} চাল নিন।"
    spoken = f"আজ {left} পাঁচ কিলোগ্রাম{right} চাল নিন।"
    for route in ("bn", "auto"):
        assert list(pieces(bengali, route)) == [("bn", spoken, len(bengali))]
    english = f"Weight {left}5 kg{right}."
    assert list(pieces(english, "auto")) == [("en", english, len(english))]
    first = f"Weight {left}1,250 kg-এর{right},"
    mixed = first + " ready.\r\n" + bengali
    assert list(sentence_pieces(mixed, "auto")) == [
        ("en", "Weight", 6, 0),
        ("bn", f"{left} এক হাজার দুইশো পঞ্চাশ কিলোগ্রামের{right},", len(first), 0),
        ("en", "ready.", mixed.index("\r"), 0),
        ("bn", spoken, len(mixed), mixed.index("আজ")),
    ]


def test_metric_wrappers_require_one_complete_pair_on_the_same_line():
    from catalog import Problem

    for value in ["(5 kg”", "“৫ kg)", "‘5 kg", "5 kg’", "(৫ kg).txt", "‘5 kg’data",
                  "(5\r\nkg)", "(৫ kg/s)", "ID(5 kg)", "“01,200 kg”", "(5 kg))", "((5 kg))"]:
        with pytest.raises(Problem):
            list(pieces("আজ " + value, "bn"))


def test_metric_symbols_keep_context_and_boundaries():
    from catalog import Problem

    for text in ["Length 2 km.", "Weight 1,250 kg.", "The distance is 5km."]:
        assert list(pieces(text, "auto")) == [("en", text, len(text))]
    for bad in ["A20kg", "#10 kg", "01,200 kg", "2,5 kg", "2 kg/s", "3 km/h/s", "10 m",
                "12 cm.txt", "0.5\r\nkm", "5 ML", "10kg2", "২৫kgdata", "১০kg-এরও",
                "১০kg-এর.txt", "৫ km/h-এর", "৪ kg-এও", "১২ kg-\r\nএর", "০১ kg-এর"]:
        with pytest.raises(Problem):
            list(pieces("আজ " + bad, "bn"))
    first = "আজ ২ km হাঁটি।"
    second = "Weight 15 kg প্যাকেট।"
    script = first + "\r\n" + second
    assert list(sentence_pieces(script, "auto")) == [
        ("bn", "আজ দুই কিলোমিটার হাঁটি।", len(first), 0),
        ("en", "Weight 15 kg", script.index(" প্যাকেট"), len(first)+2),
        ("bn", "প্যাকেট।", len(script), len(first)+2),
    ]
    assert next(pieces("আজ ১২৩ জন", "auto"))[1] == "আজ একশ তেইশ জন"


@pytest.mark.parametrize("unit,spoken", [
    ("মিটার", "মিটার"), ("কেজি", "কিলোগ্রাম"), ("কেজির", "কিলোগ্রামের"),
    ("kg-এর", "কিলোগ্রামের"), ("কিলোমিটারে", "কিলোমিটারে"),
])
def test_explicit_quantity_beats_a_label_without_consuming_a_separate_code(unit, spoken):
    draft = f"Code 123 {unit}।"
    assert list(pieces(draft, "auto")) == [
        ("en", "Code", 4),
        ("bn", "একশো তেইশ " + spoken + "।", len(draft)),
    ]
    line = f"কোড ১২৩ {unit}।"
    assert list(pieces(line, "bn")) == [("bn", "কোড একশো তেইশ " + spoken + "।", len(line))]
    for separator in [", ", "\r\n"]:
        script = "কোড ১২৩" + separator + unit + "।"
        assert next(pieces(script, "auto"))[1].startswith("কোড এক দুই তিন")


@pytest.mark.parametrize("phone", [
    "(+880) 10 2345 6789", "(+880)1023456789", "(+880)-1023-456-789",
    "+880 (10) 2345-6789", "+880(10)23456789", "(+880)\t10-2345-6789",
])
def test_complete_international_prefix_keeps_one_reading_and_plus(phone):
    from bangla_text import normalize

    bengali = phone.translate(str.maketrans("0123456789", "০১২৩৪৫৬৭৮৯"))
    control = "প্লাস আট আট শূন্য এক শূন্য দুই তিন চার পাঁচ ছয় সাত আট নয়"
    for number in [phone, bengali]:
        assert normalize(number) == control
        draft = f"ফোন {number} এখন।"
        assert list(pieces(draft, "auto")) == [("bn", "ফোন " + control + " এখন।", len(draft))]
    text = f"Call {phone} এখন।"
    assert list(pieces(text, "auto")) == [
        ("en", "Call plus eight eight zero one zero two three four five six seven eight nine", text.index(" এখন")),
        ("bn", "এখন।", len(text)),
    ]
    plain = "Call " + phone + "."
    # The spoken phrase folds horizontal whitespace. Offsets always use the draft.
    assert list(pieces(plain, "auto")) == [("en", plain.replace("\t", " "), len(plain))]
    switched = "Call " + bengali + " এখন।"
    assert list(pieces(switched, "auto")) == [
        ("en", "Call", 4), ("bn", control + " এখন।", len(switched)),
    ]


@pytest.mark.parametrize("value", ["২৫", "2.50", "১,২৫০", "-৩.০৭", "+১২"])
def test_bengali_spaced_percent_preserves_quantity_and_offsets(value):
    from bangla_text import normalize

    for separator in [" ", "\t", "  "]:
        text = f"আজ {value}{separator}% হবে।"
        compact = f"আজ {value}% হবে।"
        expected = normalize(compact)
        assert "শতাংশ" in expected and "%" not in expected and normalize(text) == expected
        assert list(pieces(text, "auto")) == [("bn", expected, len(text))]
    for unit in ["শতাংশ", "শতাংশের"]:
        draft = "Offer 25 " + unit + " বেশি।"
        assert list(pieces(draft, "auto")) == [
            ("en", "Offer", 5), ("bn", "পঁচিশ " + unit + " বেশি।", len(draft)),
        ]


def test_spaced_percent_does_not_swallow_an_identifier_or_cross_a_line():
    from bangla_text import SPACED_PERCENT

    for bad in ["ID123 %", "0.3.4 %", "৩\n%", "#২৫ %", "২৫ %%", "৫ %data", "২,৩ %", "১২ %/s"]:
        assert not SPACED_PERCENT.search(bad)
    plain = "Sales 25 % today."
    assert list(pieces(plain, "auto")) == [("en", plain, len(plain))]
    draft = "কোড ১২৩ % হবে।"
    assert list(pieces(draft, "bn")) == [("bn", "কোড একশ তেইশ শতাংশ হবে।", len(draft))]


def test_partial_or_attached_international_prefix_is_not_a_mobile():
    from bangla_text import READ_DIGITS

    for number in ["(+880)", "(880) 10 2345 6789", "(+880) 10 2345 678", "(+880) 10 2345 67890",
                   "(+880) 10 2345 6789 1", "(+880)\n10 2345 6789", "(+880) 10 2026-12-24",
                   "+880 (10 2345 6789", "+880 (20) 2345 6789", "ID(+880) 10 2345 6789",
                   "(+880) 10 2345 6789.txt", "3+(+880) 10 2345 6789", "+880 (10) 2345 6789/2"]:
        assert not READ_DIGITS.search(number)


def test_labelled_digit_switches_keep_script_offsets_and_real_boundaries():
    first = "আজ OTP: ১২৩ ৪৫৬ দিন।"
    second = "PIN 34-56 লিখুন।"
    script = first + "\r\n" + second
    split = len(first) + 2
    assert list(sentence_pieces(script, "auto")) == [
        ("bn", "আজ", 2, 0),
        ("en", "OTP", 6, 0),
        ("bn", "এক দুই তিন চার পাঁচ ছয় দিন।", len(first), 0),
        ("en", "PIN three four five six", split + len("PIN 34-56"), split),
        ("bn", "লিখুন।", len(script), split),
    ]
    for source in ["PIN: 0123", "Code 123 456", "Code 2026-12-24", "OTP 123.50", "A-PIN 1234"]:
        assert list(pieces(source, "auto")) == [("en", source, len(source))]
    for label in ["ID", "Order", "#Code", "myOTP", "A-PIN", "File.code"]:
        assert next(pieces(f"{label} 1234 দিন।", "auto"))[1] == label + " 1234"
    assert next(pieces("Code 1,234 টাকা।", "auto"))[1] == "Code"
    assert next(pieces("OTP 123 4567 দিন।", "auto"))[1] == "OTP 123 4567"
    assert next(pieces("PIN 010 2345 6789 দিন।", "auto"))[1].startswith("PIN zero one zero two")
    text = "Call +880 10 2345 6789 এখন।"
    assert next(pieces(text, "auto")) == (
        "en", "Call plus eight eight zero one zero two three four five six seven eight nine",
        text.index(" এখন"),
    )
    long_text = "আজ Total 1,234 কেজি। PIN ১২-৩৪ বলুন। " * 150
    parts = list(pieces(long_text, "auto"))
    assert all(0 < len(s) <= 210 for _, s, _ in parts)
    assert [p[2] for p in parts] == sorted(p[2] for p in parts)
    assert parts[-1][2] == len(long_text.rstrip())


@pytest.mark.parametrize("title, expanded", [
    ("Mr.", "Mister"), ("Mrs.", "Missus"), ("Ms.", "Miz"), ("Prof.", "Professor"),
])
def test_english_name_titles_in_bengali_sentences(title, expanded):
    script = f"আজ {title} Hasan আসবেন।"
    assert list(sentence_pieces(script, "auto")) == [
        ("bn", "আজ", 2, 0),
        ("en", expanded + " Hasan", script.index(" আসবেন"), 0),
        ("bn", "আসবেন।", len(script), 0),
    ]
    line = f"{title}\tহাসান আসবেন।"
    assert list(pieces(line, "auto")) == [("en", expanded, len(title)), ("bn", "হাসান আসবেন।", len(line))]
    plain = f"{title} Hasan arrived."
    assert list(pieces(plain, "en")) == [("en", expanded + " Hasan arrived.", len(plain))]


@pytest.mark.parametrize("line", [
    "Delay 5 ms. Start again.", "Use file.Mr. Ray arrived.", "Mr.\r\nHasan এলেন।",
    "Prof. 20 জন।", "Ms. lower case.", "Visit /Mr. Hall today.", "MR. Ali এসেছে।",
])
def test_title_exceptions_do_not_join_sentences_or_paragraphs(line):
    parts = list(sentence_pieces(line, "auto"))
    assert len({p[3] for p in parts}) == 2
    assert parts[-1][2] == len(line)
    assert not any(p[1].startswith(("Mister", "Miz", "Professor")) for p in parts)


@pytest.mark.parametrize("typed, spoken", [
    ("ডা. এ. কে. রহমান", "ডাক্তার এ কে রহমান"),
    ("ড. এম. এ. করিম", "ডক্টর এম এ করিম"),
    ("জনাব এ.বি. সিদ্দিক", "জনাব এ বি সিদ্দিক"),
    ("মো. এস. এম. হাসান", "মোহাম্মদ এস এম হাসান"),
    ("অধ্যাপক এ. এস. এম. আলী", "অধ্যাপক এ এস এম আলী"),
])
def test_bengali_name_initials_keep_one_phrase_and_source_positions(typed, spoken):
    first = "আজ " + typed + " আসবেন।"
    for voice in ("bn", "auto"):
        assert list(sentence_pieces(first, voice)) == [
            ("bn", "আজ " + spoken + " আসবেন।", len(first), 0)
        ]
    line = first + " Welcome."
    assert list(sentence_pieces(line, "auto"))[-1] == ("en", "Welcome.", len(line), len(first))


@pytest.mark.parametrize("source", [
    "জনাব এ. বি.", "আলোচনা এ. বি. হাসান", "জনাব এ.\rবি. হাসান", "জনাব এ. বি.\nহাসান",
    "জনাব এ. বি. ১২৩", "জনাব এম. করিম", "জনাব এ. বি. সি. ডি. হাসান",
    "#জনাব এ. বি. রায়", "জনাব এ. বি. হাসান.txt", "জনাব এ. বি. example",
])
def test_initials_need_a_title_and_same_line_name(source):
    from narration import TITLED_INITIALS

    assert not TITLED_INITIALS.search(source)
