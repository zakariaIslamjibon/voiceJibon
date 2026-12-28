"""Bounded speech preparation with end offsets in the original script."""

import re
import unicodedata

from bangla_text import (
    BDT,
    BENGALI_RANGE,
    CLOCK,
    CODE_SEPARATOR,
    CODE_VALUE,
    INFLECTED_QUANTITY,
    MEASURE_NUMBER,
    MEASURE_WORDS,
    METRIC,
    NUMBER_END,
    NUMBER_START,
    READ_DIGITS,
    SHORT,
    SPACED_PERCENT,
    TAKA,
    TEMPERATURE,
    abbreviations,
    digits,
    normalize,
)
from catalog import Problem

LIMIT = 210
BENGALI = re.compile("[ঀ-৿]")
LATIN = re.compile("[a-zA-Z]")
# Bengali dialogue often omits a space after the danda or ends inside quotes.
# Keep closing punctuation with the spoken sentence and retain original offsets.
BOUNDARY = re.compile(
    r"\r\n?|\n|(?<=[.!?।])(?=\s)"
    r"|(?<=।)(?=[ঀ-৿A-Za-z0-9“‘])"
    r"|(?<=[!?])(?=[ঀ-৿])"
    r"|(?<=[ঀ-৿][!?])(?=[A-Za-z])"
    r"""|(?<=[.।!?])(?P<closing>[”’"')\]}]{1,3})(?=\s|[ঀ-৿A-Za-z0-9“‘])"""
)
# A number followed by an explicit Bengali unit belongs to that voice, even
# when the previous label is English. Keep unlabelled numbers with their context.
QUANTITY = (
    rf"""{NUMBER_START}["“‘(]?{MEASURE_NUMBER}[ \t]{{1,8}}(?:"""
    + "|".join(map(re.escape, sorted(MEASURE_WORDS, key=len, reverse=True)))
    + r""")["”’)]?"""
)
ENGLISH_CODE = (
    rf"{NUMBER_START}(?P<en_label>(?i:otp|pin|code|passcode)(?:[ \t]{{1,4}}(?i:number))?)"
    rf"{CODE_SEPARATOR}(?P<en_code>{CODE_VALUE}){NUMBER_END}"
)
ENGLISH_DIGITS = ("zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine")
WORD = re.compile(
    rf"(?:{CLOCK.pattern}|{READ_DIGITS.pattern}|{BDT.pattern}|{TAKA.pattern}|{TEMPERATURE.pattern}"
    rf"|{BENGALI_RANGE.pattern}|{QUANTITY}|{ENGLISH_CODE}|{METRIC.pattern}|{INFLECTED_QUANTITY.pattern}|{SPACED_PERCENT.pattern})"
    rf"[।,!?;.:]{{0,4}}(?=\s|$)|(?:৳[ \t]{{1,8}}(?=\d))?\S{{1,{LIMIT}}}"
)
SCRIPT_CHANGE = re.compile(r"(?<=[ঀ-৿])(?=[a-zA-Z])|(?<=[a-zA-Z])(?=[ঀ-৿])")
ENGLISH_SUFFIX = re.compile(r"[a-zA-Z0-9]+-(?=[অ-হ])")
DOCTOR = re.compile(r"(?i)\bDr\.$")
# A title and a following Bengali name form one phrase. Do not consume a
# paragraph boundary, a filename component or a suffix inside another word.
NAME_PREFIX = re.compile(r"(?<![\wঀ-৿.#/-])মো\.(?=[ \t]{1,8}[অ-হড়ঢ়য়])")


# Bengali spellings of letter names after a title, e.g. ডা. এ. কে. রহমান.
# Restrict to two or three initials with a following Bengali name on this line.
_INITIAL = r"(?:এ|বি|সি|ডি|ই|এফ|জি|এইচ|আই|জে|কে|এল|এম|এন|ও|পি|কিউ|আর|এস|টি|ইউ|ভি|ডব্লিউ|এক্স|ওয়াই|জেড)\."
TITLED_INITIALS = re.compile(
    r"(?<![\wঀ-৿.#/-])(?P<title>ডা\.|ড\.|প্রফে\.|মোঃ|ডাক্তার|ডক্টর|অধ্যাপক|জনাব|মোহাম্মদ)[ \t]{1,8}"
    rf"(?P<letters>{_INITIAL}(?:[ \t]{{0,8}}{_INITIAL}){{1,2}})"
    r"(?=[ \t]{1,8}[অ-হড়ঢ়য়][ঀ-ৣ]{1,36}(?![\wঀ-৿./-]))"
)


def join_initials(match):
    # One space per period keeps positions in the original manuscript stable.
    offset = match.start("letters") - match.start()
    return match[0][:offset] + match["letters"].replace(".", " ")


# Substitute only an isolated title followed by a likely name on this line.
# Lowercase "ms." can mean milliseconds. A full stop inside a path is not a title.
TITLES = {"Mr.": "Mister", "Mrs.": "Missus", "Ms.": "Miz", "Prof.": "Professor"}
NAME_START = re.compile(r"[ \t]{1,8}(?:[A-Z][a-z]|[অ-হড়ঢ়য়])")


def name_title(text, end, following=None):
    if not NAME_START.match(text, end if following is None else following):
        return False
    for title in TITLES:
        start = end - len(title)
        if start < 0 or not text.startswith(title, start):
            continue
        if start == 0 or text[start - 1].isspace() or (
            following is not None and following > end and text[start - 1] in "“‘\"'([{"
        ):
            return True
    return False


def sentences(text):
    start = 0
    for match in BOUNDARY.finditer(text):
        end = match.end() if match["closing"] else match.start()
        if end <= start:
            continue
        mark = match.start()
        if mark > start and text[mark - 1] == "." and (match["closing"] or not match[0]):
            tail = text[max(start, mark - 24) : mark]
            if DOCTOR.search(tail) or name_title(text, mark, end) or any(
                m.end() == len(tail) for m in SHORT.finditer(tail)
            ):
                continue
        yield start, end
        start = match.end()
    if start < len(text):
        yield start, len(text)


def english_digits(value):
    sign = "plus " if value.startswith(("+", "(+")) else ""
    return sign + " ".join(ENGLISH_DIGITS[int(c)] for c in value if c.isdecimal())


def words(text, start, end, voice, mixed):
    """Separate joined scripts without losing positions in the stored draft."""
    for match in WORD.finditer(text, start, end):
        pos = match.start()
        if match["unit"] or match["after_bdt"] or match["before_bdt"]:
            # Preserve adjoining Bengali digits and Latin units as a single
            # source span. The surrounding voice decides how to say the unit.
            yield match[0], pos, match.end()
            continue
        if mixed and match["en_code"]:
            # Never give Piper Bengali numerals or let Swara read a PIN as a
            # quantity. Keep the original label and code positions for retries.
            yield match["en_label"], pos, match.end("en_label")
            code = match["en_code"]
            spoken = digits(code) if BENGALI.search(code) else english_digits(code)
            suffix = text[match.end("en_code") : match.end()]
            yield spoken + suffix, match.start("en_code"), match.end()
            continue
        if voice == "auto":
            # Windows 11-এ and project-টি have a Bengali suffix on an English stem.
            stem = ENGLISH_SUFFIX.match(text, pos, match.end())
            if stem:
                yield text[pos : stem.end() - 1], pos, stem.end() - 1
                pos = stem.end()
            for boundary in SCRIPT_CHANGE.finditer(text, pos, match.end()):
                if boundary.start() > pos:
                    yield text[pos : boundary.start()], pos, boundary.start()
                    pos = boundary.start()
        yield text[pos : match.end()], pos, match.end()


def pieces(text, voice):
    """Yield language, spoken content and source position without splitting a book into lists."""
    for lang, spoken, end, _ in sentence_pieces(text, voice):
        yield lang, spoken, end


def sentence_pieces(text, voice):
    """Keep the sentence start stable across switches of language or model windows."""
    if voice == "en" and BENGALI.search(text):
        raise Problem("Choose Auto or Bengali for Bengali text.")
    if voice == "bn" and LATIN.search(METRIC.sub("", TEMPERATURE.sub("", BDT.sub("", text)))):
        raise Problem("Choose Auto for mixed English and Bengali.")
    # Reuse the existing মোঃ expansion. Both spellings have the same length,
    # so marks and retries continue to point into the unmodified draft.
    if "মো." in text:
        text = NAME_PREFIX.sub("মোঃ", text)
    if "." in text and voice != "en":
        text = TITLED_INITIALS.sub(join_initials, text)
    for start, end in sentences(text):
        mixed = voice == "auto" and BENGALI.search(text, start, end) is not None
        last = "bn" if voice == "bn" or mixed else "en"
        part = ""
        offset = start
        for word, left, right in words(text, start, end, voice, mixed):
            if word in TITLES and name_title(text, right):
                word = TITLES[word]
            lang = voice
            if voice == "auto":
                lang = (
                    "bn"
                    if BENGALI.search(word) or (last == "bn" and (TEMPERATURE.match(word) or METRIC.match(word) or BDT.match(word)))
                    else "en"
                    if LATIN.search(word)
                    else last
                )
            if lang == "bn":
                continuation = left > start and text[left - 1].isdecimal()
                leading = re.match(r"\d+", word) if continuation else None
                if leading:
                    word = digits(leading[0]) + " " + word[leading.end() :]
                word = normalize(abbreviations(word))
            else:
                # An ASCII phone in a Bengali sentence follows the preceding
                # voice. Piper otherwise treats its groups as large quantities.
                if mixed and (number := READ_DIGITS.match(word)) and number["mobile"]:
                    word = english_digits(number["mobile"]) + word[number.end():]
                word = unicodedata.normalize("NFC", DOCTOR.sub("Doctor", word))
            for token in word.split():
                if part and (last != lang or len(part) + len(token) + 1 > LIMIT):
                    if any(c.isalnum() for c in part):
                        yield last, part, offset, start
                    part = ""
                # An expanded abbreviation may exceed a single model window.
                for pos in range(0, len(token), LIMIT):
                    if pos:
                        yield lang, part, offset, start
                        part = ""
                    part = (part + " " if part else "") + token[pos : pos + LIMIT]
                last = lang
            offset = right
        if part and any(c.isalnum() for c in part):
            yield last, part, offset, start
