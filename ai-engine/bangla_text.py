"""Speech-only Bengali normalization. Never change stored scripts."""

import re
import unicodedata
from datetime import date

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
NUMERAL = re.compile(r"(?<!\d)(?:৳[ \t]*)?[+-]?\d+(?:[,.:/-]\d+)*%?")
# Use the same bounded Indian and western groupings for prices and measures.
WHOLE = (
    r"(?:[1-9১-৯]\d{0,8}|[0০]|[1-9১-৯]\d{0,2}(?:,\d{3}){1,2}"
    r"|[1-9১-৯]\d?(?:,\d{2}){1,2},\d{3})"
)
UNSIGNED_MEASURE = rf"{WHOLE}(?:\.\d{{1,6}})?"
MEASURE_NUMBER = rf"[+-]?{UNSIGNED_MEASURE}"
# Only an en dash between unsigned measurements with one shared unit.
# Hyphens can belong to dates, phone groups, subtraction or product IDs.
MEASURE_RANGE = rf"{UNSIGNED_MEASURE}[ \t]{{0,4}}–[ \t]{{0,4}}{UNSIGNED_MEASURE}"
# A complete quantity is required. Exclude ambiguous single letters, file
# extensions, unknown rates and model identifiers. Keep this list in sync
# with SignatureSession.MetricUnit in the Windows language check.
METRIC_NAMES = {
    "kg": "কিলোগ্রাম", "km": "কিলোমিটার", "km/h": "কিলোমিটার প্রতি ঘণ্টা",
    "cm": "সেন্টিমিটার", "mm": "মিলিমিটার", "ml": "মিলিলিটার", "mL": "মিলিলিটার",
}
FULL_MEASURES = {
    "মিটার", "কিলোমিটার", "মিলিমিটার", "সেন্টিমিটার", "লিটার", "মিলিলিটার", "কিলোগ্রাম", "গ্রাম",
}
MEASURE_FOLLOWS = re.compile(
    r"[ \t]{0,8}(?:" + "|".join(sorted(FULL_MEASURES)) + r")(?:ের?)?(?![\wঀ-৿])"
)
METRIC_SYMBOL = r"(?:km/h|(?:kg|km|cm|mm|ml|mL)(?:-এর?)?)"
METRIC_END = r"(?=[।,!?;.:]{0,4}(?:\s|$))"
METRIC_UNIT = METRIC_SYMBOL + METRIC_END


def paired_amount(body, prefix=""):
    # Each branch is also embedded in narration.WORD. Keep group names
    # distinct and match only one complete pair before the word boundary.
    pairs = (("paren", "(", ")"), ("curly", "“", "”"), ("single", "‘", "’"),
             ("plain", '"', '"'), ("apostrophe", "'", "'"))
    opening = "|".join(f"(?P<{prefix}{key}>{re.escape(left)})" for key, left, _ in pairs)
    closing = "".join(f"(?({prefix}{key}){re.escape(right)})" for key, _, right in pairs)
    return re.compile(
        rf"(?<!\S)(?P<{prefix}opening>{opening})?{body}(?P<{prefix}closing>{closing}){METRIC_END}"
    )


METRIC = paired_amount(rf"(?P<measure>{MEASURE_NUMBER}|{MEASURE_RANGE})[ \t]{{0,8}}(?P<unit>{METRIC_SYMBOL})")
RANGE_UNITS = FULL_MEASURES | {"সেকেন্ড", "মিনিট", "ঘণ্টা", "দিন", "সপ্তাহ", "মাস", "বছর"}
BENGALI_RANGE = paired_amount(
    rf"{MEASURE_RANGE}[ \t]{{1,8}}(?:{'|'.join(sorted(RANGE_UNITS))})", "range_"
)


def spoken_metric(match):
    unit, _, ending = match["unit"].partition("-")
    suffix = {"": "", "এ": "ে", "এর": "ের"}[ending]
    measure = match["measure"].replace("–", " থেকে ")
    return (match["opening"] or "") + measure + " " + METRIC_NAMES[unit] + suffix + match["closing"]


NUMBER_START = r"(?<![\wঀ-৿৳#+/-])(?<!\d[.,:])"
NUMBER_END = r"(?![\wঀ-৿%]|[,.:/-]\d)"
SPACED_PERCENT = re.compile(
    rf"{NUMBER_START}(?P<percent>{MEASURE_NUMBER})[ \t]{{1,8}}%{METRIC_END}"
)
# Keep a decimal amount and the explicit currency word in one model input,
# including when the amount uses ASCII digits after an English phrase.
MONEY = rf"[+-]?{WHOLE}(?:\.\d{{1,2}})?"
BDT = paired_amount(
    rf"(?:BDT[ \t]{{1,8}}(?P<after_bdt>{MONEY})|(?P<before_bdt>{MONEY})[ \t]{{1,8}}BDT)"
    r"(?:[ \t]{1,8}টাকা)?", "bdt_"
)
TAKA = re.compile(
    rf"{NUMBER_START}(?:৳[ \t]{{0,8}})?(?P<amount>{MONEY})"
    r"[ \t]{0,8}টাকা(?![\wঀ-৿])"
)
# Only explicit temperature scales. A bare degree symbol may be an angle.
TEMPERATURE = re.compile(
    r"(?<![\wঀ-৿৳#+/-])(?<!\d[.,:])"
    r"(?P<degrees>[+-]?\d{1,4}(?:\.\d{1,3})?)[ \t]{0,4}"
    r"(?P<scale>°[ \t]{0,2}[CF]|℃|℉)(?![\wঀ-৿%/+°-])"
)


def spoken_temperature(match):
    unit = "সেলসিয়াস" if match["scale"].endswith(("C", "℃")) else "ফারেনহাইট"
    return f"{match['degrees']} ডিগ্রি {unit}"


MONTHS = [
    "জানুয়ারি",
    "ফেব্রুয়ারি",
    "মার্চ",
    "এপ্রিল",
    "মে",
    "জুন",
    "জুলাই",
    "আগস্ট",
    "সেপ্টেম্বর",
    "অক্টোবর",
    "নভেম্বর",
    "ডিসেম্বর",
]
ISO = re.compile(r"(\d{4})-(\d{2})-(\d{2})")
DAY_FIRST = re.compile(r"(\d{1,2})/(\d{1,2})/(\d{4})")
# Keep the time and its Bengali case ending together. Restrict spaces to the
# same line and avoid expanding fragments of identifiers or longer timestamps.
CLOCK = re.compile(
    r"(?<![\wঀ-৿#+/-])(?<!\d[.,:])"
    r"(?:(?P<period>ভোর|সকাল|দুপুর|বিকেল|বিকাল|সন্ধ্যা|রাত)[ \t]{1,8})?"
    r"(?P<hour>\d{1,2}):(?P<minute>\d{2})"
    r"(?:[ \t]{0,8}(?P<ending>-?টা(?:য়|য়|র)?|মিনিট(?:ের?)?|-এর?))?"
    r"(?![\wঀ-৿%]|[,.:/-]\d)"
)
UNITS = {
    "কি.মি.": "কিলোমিটার",
    "কি.গ্রা.": "কিলোগ্রাম",
    "কে.জি.": "কিলোগ্রাম",
    "সে.মি.": "সেন্টিমিটার",
    "মি.মি.": "মিলিমিটার",
    "কি.মি./ঘণ্টা": "কিলোমিটার প্রতি ঘণ্টা",
    "কেজি.": "কিলোগ্রাম",
    "কিমি.": "কিলোমিটার",
    "সেমি.": "সেন্টিমিটার",
    "মিমি.": "মিলিমিটার",
    "ডা.": "ডাক্তার",
    "ডাঃ": "ডাক্তার",
    "ড.": "ডক্টর",
    "প্রফে.": "প্রফেসর",
    "নং": "নম্বর",
    "মোঃ": "মোহাম্মদ",
    "মি.লি.": "মিলিলিটার",
    "কিমি/ঘণ্টা": "কিলোমিটার প্রতি ঘণ্টা",
}
MEASURES = (
    "কিমি/ঘণ্টা", "মি.লি.", "কেজি.", "কিমি.", "সেমি.", "মিমি.",
    "কি.মি.", "কি.গ্রা.", "কে.জি.", "সে.মি.", "মি.মি.", "কি.মি./ঘণ্টা",
)
MEASURE_FORMS = {form: UNITS[unit] for unit in MEASURES for form in (unit, unit.removesuffix("."))}
# The ending changes with the expanded noun, e.g. কেজির → কিলোগ্রামের.
# Only expand one of these complete forms after an explicit quantity.
INFLECTED_MEASURES = {
    short + ending: MEASURE_FORMS[short] + expanded
    for short in ("কেজি", "কিমি", "সেমি", "মিমি")
    for ending, expanded in (("র", "ের"), ("তে", "ে"))
}
INFLECTED_QUANTITY = re.compile(
    rf"(?<!\S)(?P<count>{MEASURE_NUMBER})[ \t]{{0,8}}(?P<short>"
    + "|".join(map(re.escape, sorted(INFLECTED_MEASURES)))
    + r")(?=[।,!?;.:]{0,4}(?:\s|$))"
)
MEASURE_WORDS = set(MEASURE_FORMS) | set(MEASURE_FORMS.values()) | FULL_MEASURES | {"শতাংশ", "শতাংশের"}
MEASURE_WORDS.update(unit + ending for unit in FULL_MEASURES for ending in ("ে", "ের"))
# Match a complete unit in either script before interpreting the number as
# a labelled code. A comma or a new line separates a real code from the unit.
_UNIT_AFTER_CODE = "|".join(map(re.escape, sorted(MEASURE_WORDS | set(INFLECTED_MEASURES))))
CODE_SEPARATOR = r"(?:[ \t]{1,4}|[ \t]{0,2}:[ \t]{0,4})"
CODE_VALUE = (
    r"(?:\d{2}[ \t-]\d{2}|\d{3}[ \t-]\d{3}|\d{4}[ \t-]\d{4}|\d{3,8})(?![ \t]+\d)"
    rf"(?![ \t]{{1,8}}(?:{METRIC_UNIT}|(?:%|BDT|{_UNIT_AFTER_CODE}){METRIC_END}))"
)
# Keep explicit code labels and complete local or international mobile
# forms intact before narration splits words. Never span a new line.
_COUNTRY = r"[8৮][8৮][0০]"
# After 01x, accept complete 4-3-4 and 5-2-2-2 groupings in addition to
# the legacy forms. Keep malformed continuations and identifiers out.
_GROUPED_TAIL = (
    r"(?:\d[ \t-]\d{3}[ \t-]\d{4}|\d{2}(?:[ \t-]\d{2}){3})"
    r"(?![ \t]+\d)(?=[।,!?;.:]{0,4}(?:\s|$))"
)
_MOBILE_TAIL = rf"(?:\d{{2}}[ \t-]?\d{{3}}[ \t-]?\d{{3}}|[ \t-]\d{{4}}[ \t-]?\d{{4}}|{_GROUPED_TAIL})"
# Require a plus sign for a parenthesized country or network prefix. A
# bare three-digit value in parentheses is not itself a dialing prefix.
_INTERNATIONAL = (
    rf"(?:\(\+{_COUNTRY}\)[ \t-]?[1১]\d{_MOBILE_TAIL}"
    rf"|\+{_COUNTRY}[ \t]?\([1১]\d\)[ \t-]?\d{{4}}[ \t-]?\d{{4}})"
    r"(?![ \t]+\d)(?=[।,!?;.:]{0,4}(?:\s|$))"
)
READ_DIGITS = re.compile(
    rf"{NUMBER_START}(?:(?P<label>(?:কোড|পিন|ওটিপি)(?:[ \t]{{1,4}}নম্বর)?)"
    rf"{CODE_SEPARATOR}(?P<code>{CODE_VALUE})"
    rf"|(?P<mobile>{_INTERNATIONAL}|(?:[0০]|\+?{_COUNTRY}[ \t-]?)[1১]\d{_MOBILE_TAIL}))"
    + NUMBER_END
)
UNITS.update(MEASURE_FORMS)
SHORT = re.compile(
    r"(?:(?<![\wঀ-৿])(?:"
    + "|".join(map(re.escape, sorted(UNITS, key=len, reverse=True)))
    + r")|(?<=\d)(?:"
    + "|".join(map(re.escape, sorted(MEASURE_FORMS, key=len, reverse=True)))
    + r"))(?=\s|$|[।,!?;:“”‘’'\"()\[\]])"
)


def abbreviations(text):
    text = INFLECTED_QUANTITY.sub(lambda m: m["count"] + " " + INFLECTED_MEASURES[m["short"]], text)
    return SHORT.sub(lambda m: UNITS[m[0]], text)


def cardinal(n, *, currency=False):
    for base, unit in SCALES:
        if n >= base:
            first, rest = divmod(n, base)
            # The short ending can disappear before a counter or measure.
            # Use the long form for prices, temperatures and explicit measures.
            if base == 100 and (currency or not rest):
                unit = "শো"
            left = cardinal(first, currency=currency) + unit
            return left + (" " + cardinal(rest, currency=currency) if rest else "")
    return SMALL[n]


def digits(text):
    return " ".join(SMALL[int(c)] for c in text if c.isdecimal())


def spoken_clock(match):
    hour, minute = int(match["hour"]), int(match["minute"])
    if hour > 23 or minute > 59:
        return match[0]  # Leave invalid times to the ordinary digit fallback.
    ending = unicodedata.normalize("NFC", match["ending"] or "").removeprefix("-")
    # Read a 24-hour timetable in ordinary Bengali. Keep the author's day part
    # when supplied, and never infer morning versus evening for hours 1–12.
    period = match["period"]
    if not period:
        if hour == 0 or hour >= 20:
            period = "রাত"
        elif hour >= 18:
            period = "সন্ধ্যা"
        elif hour >= 15:
            period = "বিকেল"
        elif hour >= 13:
            period = "দুপুর"
    words = (period + " " if period else "") + cardinal(hour % 12 or 12) + "টা"
    if minute:
        words += f" {cardinal(minute)} মিনিট"
    if ending in ("টায়", "মিনিটে", "এ"):
        words += "ে" if minute else "য়"
    elif ending in ("টার", "মিনিটের", "এর"):
        words += "ের" if minute else "র"
    return f" {words} "


def calendar(raw):
    if iso := ISO.fullmatch(raw):
        year, month, day = map(int, iso.groups())
    elif local := DAY_FIRST.fullmatch(raw):
        day, month, year = map(int, local.groups())
        # A slash date with two possible orders may also be a code.
        if day <= 12:
            return None
    else:
        return None
    if year < 1000:
        return None
    try:
        date(year, month, day)
    except ValueError:
        return None
    return f"{cardinal(day)} {MONTHS[month - 1]} {cardinal(year)}"


def spoken(match):
    raw = match[0]
    taka = raw.startswith("৳")
    if taka:
        raw = raw[1:].lstrip()
    prefix = match.string[max(0, match.start() - 1) : match.start()]
    following = match.string[match.end() : match.end() + 1]
    if not taka and prefix != "#" and not prefix.isalnum() and not following.isalnum():
        reading = calendar(raw)
        if reading:
            return f" {reading} "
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
        or prefix == "#"
    ):
        body = digits(whole)
    else:
        # The short hundred ending can sound like an isolated letter before degrees.
        degrees = match.string.startswith(" ডিগ্রি ", match.end())
        measure = not suffix and MEASURE_FOLLOWS.match(match.string, match.end()) is not None
        body = cardinal(int(whole), currency=taka or degrees or measure)
        if taka and not suffix and len(fraction) <= 2:
            coins = int(fraction.ljust(2, "0"))
            tail = f" {cardinal(coins)} পয়সা" if coins else ""
            return f" {sign}{body} টাকা{tail} "
        if (
            not taka
            and not dot
            and not suffix
            and match.string.startswith(("টা", "টি", "জন"), match.end())
        ):
            return " " + sign + body
    if dot:
        body += (" দশমিক " if fraction.isdecimal() else " ") + digits(fraction)
    return " " + sign + body + suffix + (" টাকা " if taka else " ")


def normalize(text):
    def read_digits(match):
        if match["label"]:
            return match["label"] + " " + digits(match["code"]) + " "
        number = match["mobile"]
        return ("প্লাস " if number.startswith(("+", "(+")) else "") + digits(number) + " "

    text = READ_DIGITS.sub(read_digits, text)
    if "–" in text:
        text = BENGALI_RANGE.sub(lambda m: m[0].replace("–", " থেকে "), text)
    if "BDT" in text:
        text = BDT.sub(
            lambda m: (m["bdt_opening"] or "") + "৳" + (m["after_bdt"] or m["before_bdt"]) + m["bdt_closing"],
            text,
        )
    if "%" in text:
        text = SPACED_PERCENT.sub(lambda m: m["percent"] + "%", text)
    if text and any(c in text for c in "kcm"):
        text = METRIC.sub(spoken_metric, text)
    if any(mark in text for mark in "°℃℉"):
        text = TEMPERATURE.sub(spoken_temperature, text)
    if "টাকা" in text:
        text = TAKA.sub(lambda m: "৳" + m["amount"], text)
    if ":" in text:
        text = CLOCK.sub(spoken_clock, text)
    return unicodedata.normalize("NFC", " ".join(NUMERAL.sub(spoken, text).split()))
