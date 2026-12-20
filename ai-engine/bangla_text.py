"""Speech-only Bengali normalization. Never change stored scripts."""

import re
import unicodedata

SMALL = [
    "শূন্য",
    "এক",
    "দুই",
    "তিন",
    "চার",
    "পাঁচ",
    "ছয়",
    "সাত",
    "আট",
    "নয়",
    "দশ",
    "এগারো",
    "বারো",
    "তেরো",
    "চৌদ্দ",
    "পনেরো",
    "ষোলো",
    "সতেরো",
    "আঠারো",
    "উনিশ",
    "বিশ",
    "একুশ",
    "বাইশ",
    "তেইশ",
    "চব্বিশ",
    "পঁচিশ",
    "ছাব্বিশ",
    "সাতাশ",
    "আটাশ",
    "ঊনত্রিশ",
    "ত্রিশ",
    "একত্রিশ",
    "বত্রিশ",
    "তেত্রিশ",
    "চৌত্রিশ",
    "পঁয়ত্রিশ",
    "ছত্রিশ",
    "সাঁইত্রিশ",
    "আটত্রিশ",
    "ঊনচল্লিশ",
    "চল্লিশ",
    "একচল্লিশ",
    "বিয়াল্লিশ",
    "তেতাল্লিশ",
    "চুয়াল্লিশ",
    "পঁয়তাল্লিশ",
    "ছেচল্লিশ",
    "সাতচল্লিশ",
    "আটচল্লিশ",
    "ঊনপঞ্চাশ",
    "পঞ্চাশ",
    "একান্ন",
    "বাহান্ন",
    "তিপ্পান্ন",
    "চুয়ান্ন",
    "পঞ্চান্ন",
    "ছাপ্পান্ন",
    "সাতান্ন",
    "আটান্ন",
    "ঊনষাট",
    "ষাট",
    "একষট্টি",
    "বাষট্টি",
    "তেষট্টি",
    "চৌষট্টি",
    "পঁয়ষট্টি",
    "ছেষট্টি",
    "সাতষট্টি",
    "আটষট্টি",
    "ঊনসত্তর",
    "সত্তর",
    "একাত্তর",
    "বাহাত্তর",
    "তিয়াত্তর",
    "চুয়াত্তর",
    "পঁচাত্তর",
    "ছিয়াত্তর",
    "সাতাত্তর",
    "আটাত্তর",
    "ঊনআশি",
    "আশি",
    "একাশি",
    "বিরাশি",
    "তিরাশি",
    "চুরাশি",
    "পঁচাশি",
    "ছিয়াশি",
    "সাতাশি",
    "আটাশি",
    "ঊননব্বই",
    "নব্বই",
    "একানব্বই",
    "বিরানব্বই",
    "তিরানব্বই",
    "চুরানব্বই",
    "পঁচানব্বই",
    "ছিয়ানব্বই",
    "সাতানব্বই",
    "আটানব্বই",
    "নিরানব্বই",
]

SCALES = ((10000000, " কোটি"), (100000, " লাখ"), (1000, " হাজার"), (100, "শ"))
NUMERAL = re.compile(r"(?<!\d)(?:[+-])?\d+(?:[,.:/-]\d+)*%?")
UNITS = {
    "কেজি.": "কিলোগ্রাম",
    "কিমি.": "কিলোমিটার",
    "সেমি.": "সেন্টিমিটার",
    "মিমি.": "মিলিমিটার",
    "ডা.": "ডাক্তার",
    "ডাঃ": "ডাক্তার",
    "ড.": "ডক্টর",
    "প্রফে.": "প্রফেসর",
}
SHORT = re.compile(
    r"(?<![\wঀ-৿])(?:" + "|".join(map(re.escape, UNITS)) + r")(?=\s|$|[।,!?])"
)


def abbreviations(text):
    return SHORT.sub(lambda m: UNITS[m[0]], text)


def cardinal(n):
    for base, unit in SCALES:
        if n >= base:
            first, rest = divmod(n, base)
            return cardinal(first) + unit + (" " + cardinal(rest) if rest else "")
    return SMALL[n]


def digits(text):
    return " ".join(SMALL[int(c)] for c in text if c.isdecimal())


def spoken(match):
    raw = match[0]
    sign = {"-": "ঋণাত্মক ", "+": "প্লাস "}.get(raw[0], "")
    suffix = " শতাংশ" if raw.endswith("%") else ""
    whole, dot, fraction = raw.strip("+-%").partition(".")
    if re.fullmatch(r"\d{1,3}(?:,\d{3})+|\d{1,2}(?:,\d{2})+,\d{3}", whole):
        whole = whole.replace(",", "")
    # Preserve every digit of codes, telephone numbers, dates and ambiguous groups.
    if (
        not whole.isdecimal()
        or len(whole) > 9
        or (len(whole) > 1 and int(whole[0]) == 0)
        or (dot and not fraction.isdecimal())
        or match.string[max(0, match.start() - 1) : match.start()] == "#"
    ):
        body = digits(whole)
    else:
        body = cardinal(int(whole))
    if dot:
        body += (" দশমিক " if fraction.isdecimal() else " ") + digits(fraction)
    return " " + sign + body + suffix + " "


def normalize(text):
    return unicodedata.normalize("NFC", " ".join(NUMERAL.sub(spoken, text).split()))
