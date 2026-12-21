"""Bounded speech preparation with end offsets in the original script."""

import re
import unicodedata

from bangla_text import SHORT, abbreviations, digits, normalize
from catalog import Problem

LIMIT = 210
BENGALI = re.compile("[ঀ-৿]")
LATIN = re.compile("[a-zA-Z]")
BOUNDARY = re.compile(r"(?<=[.!?।])(?=\s)|\n")
WORD = re.compile(rf"\S{{1,{LIMIT}}}")
DOCTOR = re.compile(r"(?i)\bDr\.$")


def sentences(text):
    start = 0
    for match in BOUNDARY.finditer(text):
        end = match.start()
        if end <= start:
            continue
        if text[end - 1] == ".":
            tail = text[max(start, end - 24) : end]
            if DOCTOR.search(tail) or any(
                m.end() == len(tail) for m in SHORT.finditer(tail)
            ):
                continue
        yield start, end
        start = match.end()
    if start < len(text):
        yield start, len(text)


def pieces(text, voice):
    """Yield language, spoken content and source position without splitting a book into lists."""
    if voice == "en" and BENGALI.search(text):
        raise Problem("Choose Auto or Bengali for Bengali text.")
    if voice == "bn" and LATIN.search(text):
        raise Problem("Choose Auto for mixed English and Bengali.")
    for start, end in sentences(text):
        last = (
            "bn"
            if voice == "bn" or (voice == "auto" and BENGALI.search(text, start, end))
            else "en"
        )
        part = ""
        offset = start
        for match in WORD.finditer(text, start, end):
            word = match[0]
            lang = voice
            if voice == "auto":
                lang = (
                    "bn"
                    if BENGALI.search(word)
                    else "en"
                    if LATIN.search(word)
                    else last
                )
            if lang == "bn":
                continuation = (
                    match.start() > start and text[match.start() - 1].isdecimal()
                )
                leading = re.match(r"\d+", word) if continuation else None
                if leading:
                    word = digits(leading[0]) + " " + word[leading.end() :]
                word = normalize(abbreviations(word))
            else:
                word = unicodedata.normalize("NFC", DOCTOR.sub("Doctor", word))
            for token in word.split():
                if part and (last != lang or len(part) + len(token) + 1 > LIMIT):
                    if any(c.isalnum() for c in part):
                        yield last, part, offset
                    part = ""
                # An expanded abbreviation may exceed a single model window.
                for pos in range(0, len(token), LIMIT):
                    if pos:
                        yield lang, part, offset
                        part = ""
                    part = (part + " " if part else "") + token[pos : pos + LIMIT]
                last = lang
            offset = match.end()
        if part and any(c.isalnum() for c in part):
            yield last, part, offset
