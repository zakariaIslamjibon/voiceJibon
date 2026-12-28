"""Decode synthetic Windows review exports independently of the native player."""

import argparse
import hashlib
import json
import sqlite3
import struct
import subprocess
from pathlib import Path

import numpy as np
import soundfile as sf


def check(ok, label):
    if not ok:
        raise ValueError(label)


def read(path):
    samples, rate = sf.read(path, dtype="float64")
    check(rate == 22050 and samples.ndim == 1 and len(samples) > 0, path.name)
    check(np.isfinite(samples).all() and np.std(samples) > 0.001, path.name)
    return samples


def same(a, b, label):
    check(np.array_equal(a, b), label)


def exchange(folder, base, source):
    # libsndfile reads AIFF. Use the existing FFmpeg decoder for Apple Lossless.
    import imageio_ffmpeg

    aiff = folder / (base + ".aiff")
    alac = folder / (base + ".m4a")
    info = sf.info(aiff)
    check(info.format == "AIFF" and info.subtype == "PCM_16", "AIFF encoding")
    same(source, read(aiff), aiff.name + " samples")
    print(f"{aiff.name}: {len(source)} exact frames")
    decoded = subprocess.run(
        [
            imageio_ffmpeg.get_ffmpeg_exe(), "-nostdin", "-xerror", "-v", "error",
            "-protocol_whitelist", "file", "-c:a", "alac", "-i", str(alac),
            "-map", "0:a:0", "-f", "s16le", "pipe:1",
        ],
        stdout=subprocess.PIPE,
        check=True,
        timeout=60,
    )
    audio = np.frombuffer(decoded.stdout, dtype="<i2") / 32768.0
    same(source, audio, alac.name + " samples")
    print(f"{alac.name}: {len(audio)} exact frames")


def exports(folder, base, source):
    for ext in ("wav", "flac", "mp3", "ogg"):
        path = folder / (base + "." + ext)
        audio = read(path)
        check(len(audio) == len(source), path.name + " frame count")
        if ext in ("wav", "flac"):
            same(source, audio, path.name + " samples")
            print(f"{path.name}: {len(audio)} exact frames")
        else:
            correlation = np.corrcoef(source, audio)[0, 1]
            check(correlation > 0.98, path.name + " waveform correlation")
            print(f"{path.name}: {len(audio)} frames, correlation {correlation:.6f}")
    if any((folder / (base + ext)).exists() for ext in (".aiff", ".m4a")):
        exchange(folder, base, source)


def verify_script_backup(lib, path):
    """Compare the synthetic River revision project with the archive and a native restore."""
    with sqlite3.connect((lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True) as db:
        projects = [json.loads(r[0]) for r in db.execute(
            "SELECT Value FROM Preferences WHERE Key LIKE 'project/%'"
        )]
        original, = [p for p in projects if p["Options"]["Title"] == "River revision"]
        restored, = [p for p in projects if p["Options"]["Title"] == "River revision · Restored"]
        active, = db.execute("SELECT Value FROM Preferences WHERE Key='active-project'").fetchone()
        check(active == restored["Id"] != original["Id"], "Reopened restored project")
        check(len(set(original["Takes"] + restored["Takes"])) == 6, "Six independent recordings")
        with path.open("rb") as stream:
            magic, size, digest = struct.unpack("<8sI32s", stream.read(44))
            check(magic == b"VJB01PCM" and 0 < size <= 4194304, "Script header")
            header = stream.read(size)
            check(hashlib.sha256(header).digest() == digest, "Header checksum")
            data = json.loads(header)
            for field in ("Script", "Voice", "Type"):
                check(data[field] == original[field] == restored[field], field)
            options = original["Options"]
            check(options == data["Options"] == dict(restored["Options"], Title=options["Title"]), "Settings")
            check(data["Selected"] == 2 and all(
                p["Selected"] == p["Takes"][2] for p in (original, restored)
            ), "Revision selected")
            for index, (a, b, clip) in enumerate(zip(
                original["Takes"], restored["Takes"], data["Clips"], strict=True
            )):
                length, = struct.unpack("<q", stream.read(8))
                check(0 < length < 1000000 and length % 2 == 0, "Expected short fixture")
                pcm = stream.read(length)
                check(hashlib.sha256(pcm).hexdigest().upper() == clip["Hash"], "Sample checksum")
                for key in (a, b):
                    check(len(key) == 32 and all(c in "0123456789abcdef" for c in key), "Local ID")
                    file = lib / "audio" / (key + ".wav")
                    same(read(file), np.frombuffer(pcm, dtype="<i2") / 32768.0, "Independent restored audio")
                    check(db.execute("SELECT Value FROM Preferences WHERE Key=?", ("take-" + key,)).fetchone()
                          == (clip["Settings"],), "Take settings")
                print(f"Script backup take {index + 1}: {length // 2} exact frames")
            check(not stream.read(1), "Archive end")


def verify_productions(lib):
    """Inspect independent book and episode copies after a Windows restart."""
    with sqlite3.connect((lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True) as db:
        def value(key):
            row = db.execute("SELECT Value FROM Preferences WHERE Key=?", (key,)).fetchone()
            return row[0] if row else ""

        def pcm(key):
            check(len(key) == 32 and all(c in "0123456789abcdef" for c in key), "Recording ID")
            samples = read(lib / "audio" / (key + ".wav"))
            digest = hashlib.sha256((samples * 32768).astype("<i2").tobytes()).hexdigest()
            check(digest.upper() == value("audio-pcm/" + key), "Saved sample identity")
            return samples

        for kind, title in (("book", "First book"), ("podcast", "Script dialogue")):
            prefix = f"production/{kind}/"
            index = {p["Name"]: p["Key"] for p in json.loads(value(prefix + "index"))}
            a, b = index[title], index[title + " · Restored"]
            check(a != b == value(prefix + "active"), "Independent active project")
            check(int(value("section/" + a) or 0) == int(value("section/" + b)), "Section position")
            before, after = [json.loads(value(k)) for k in (a, b)]
            ma, mb = [json.loads(value("assembled/" + k)) for k in (a, b)]
            check(ma["Id"] != mb["Id"] and ma["Sequence"] != mb["Sequence"], "Independent master")
            check(len(before) == len(after) == 3, "Three sections")
            takes = []
            for left, right in zip(before, after, strict=True):
                check(left["Clip"] != right["Clip"] and dict(left, Clip=right["Clip"]) == right,
                      "Remapped recording, unchanged title, script, lock and narrator")
                takes.append(pcm(right["Clip"]))
                same(pcm(left["Clip"]), takes[-1], "Restored section")
            full = pcm(mb["Id"])
            same(pcm(ma["Id"]), full, "Independent master")
            same(np.concatenate(takes), full, "Exact section order")
            print(f"{kind}: {[len(part) for part in takes]} -> {len(full)} restored frames")


def verify(mode, root):
    lib = root / "preview-data" / "voiceJibon"
    folder = lib / "review"
    marker = {
        "long-book": "Finished long book checks",
        "audition": "Finished paragraph checks",
        "history": "Finished history restart",
        "temperature": "Finished temperature restart",
        "library-voice": "Finished library selection restart",
        "timed": "Finished timing restart",
        "turn": "Finished turn restart",
        "loanwords": "Finished loanwords restart",
        "mixed": "Finished mixed restart",
        "titles": "Finished title restart",
        "batch30": "Finished long batch restart",
        "batch30-rules": "Finished long batch rules",
        "paragraph": "Finished paragraph restart",
        "rate": "Finished rate checks",
        "reading": "Finished reading restart",
        "speaker": "Finished speaker checks",
        "pauses": "Finished pause checks",
        "spoken": "Finished reading checks",
        "noise": "Finished noise profile checks",
        "book": "Finished book recovery checks",
        "pair": "Finished pair checks",
        "words": "Finished word position checks",
        "insert": "Finished passage replacement checks",
        "bengali": "Finished Bengali speech checks",
        "dialogue": "Finished dialogue checks",
    }[mode]
    check(marker in (folder / "checks.txt").read_text(encoding="utf-8-sig"), marker)
    with sqlite3.connect(
        (lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True
    ) as db:
        if mode == "long-book":
            check(db.execute("PRAGMA quick_check").fetchone() == ("ok",), "Book library integrity")
            sections = json.loads(db.execute("SELECT Value FROM Preferences WHERE Key='book'").fetchone()[0])
            chapter_ids = [row["Clip"] for row in sections]
            prior = (folder / "chapter-checkpoint.txt").read_text(encoding="utf-8-sig").splitlines()
            first, digest = (folder / "complete-book.txt").read_text(encoding="utf-8-sig").splitlines()
            master = json.loads(db.execute("SELECT Value FROM Preferences WHERE Key='assembled/book'").fetchone()[0])
            check(len(sections) == len(set(chapter_ids)) == 12 and chapter_ids[:5] == prior, "Retained chapter IDs")
            check(sections[0]["Locked"] and master["Id"] != first and master["Pcm"] == digest, "Rebuilt master")
            data = {key: (kind, voice, script) for key, kind, voice, script in db.execute(
                "SELECT Id,Kind,Voice,Script FROM Items"
            )}
            check(len(data) == 14 and set(data) == set(chapter_ids + [first, master["Id"]]), "No extra copies")

            def samples(key):
                check(len(key) == 32 and all(c in "0123456789abcdef" for c in key), "Invalid book ID")
                return read(lib / "audio" / (key + ".wav"))

            for n, row in enumerate(sections):
                voice = ("swara", "en", "bilingual")[n % 3]
                check(row["Voice"] == voice and data[row["Clip"]] == ("speech", voice, row["Text"]), "Chapter voice")
            book = np.concatenate([samples(key) for key in chapter_ids])
            for key in (first, master["Id"]):
                check(data[key][0] == "audiobook", "Master kind")
                same(book, samples(key), "Saved and rebuilt master")
            for name in ("Complete", "Reopened", "Rebuilt"):
                same(book, read(folder / (name + ".wav")), name + " export")
            print(f"12 ordered chapters, 2 masters, 3 exports, {len(book)} frames")
            return
        if mode == "audition":
            check(db.execute("PRAGMA quick_check").fetchone() == ("ok",), "Library integrity")
            groups = db.execute(
                "SELECT Kind,Voice,count(*) FROM Items WHERE length(Script)=2048 GROUP BY Kind,Voice"
            ).fetchall()
            check({(k, v): n for k, v, n in groups} == {
                ("speech", "swara"): 2560, ("speech", "en"): 512,
                ("cloned speech", "swara"): 512, ("reference", "swara"): 512,
            }, "Synthetic preview population")
            matches = db.execute(
                "SELECT Id FROM Items WHERE Kind='speech' AND Voice='swara' AND Script=?",
                ("আগামীকাল আবার দেখা হবে।",),
            ).fetchall()
            check(len(matches) == 1, "Unique selected source")
            key = matches[0][0]
            check(len(key) == 32 and all(c in "0123456789abcdef" for c in key), "Original sample ID")
            source = read(lib / "audio" / (key + ".wav"))
            for name in ("Retained", "Adjacent", "AfterAudition"):
                same(source, read(folder / (name + ".wav")), name + " export samples")
            print(f"Three exact exports of {len(source)} frames across 4096 additional rows")
            return
        rows = db.execute(
            "SELECT Id,Kind,Script FROM Items ORDER BY Created"
        ).fetchall()

    def take(n):
        key = rows[n][0]
        check(len(key) == 32 and all(c in "0123456789abcdef" for c in key), "Take ID")
        return read(lib / "audio" / (key + ".wav"))

    if mode == "timed":
        episode, mix, digest, copy = (folder / "turn-timing.txt").read_text(encoding="utf-8-sig").splitlines()
        selected = (folder / "turn-selection.txt").read_text(encoding="utf-8-sig").splitlines()
        check(episode == selected[0], "Original episode")
        index = {key: i for i, (key, _, _) in enumerate(rows)}
        with sqlite3.connect((lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True) as db:
            def pref(key):
                return db.execute("SELECT Value FROM Preferences WHERE Key=?", (key,)).fetchone()[0]

            original, restored = (json.loads(pref(key)) for key in (episode, copy))
            copy_mix, reset = (json.loads(pref("assembled/" + key))["Id"] for key in (copy, episode))
        check([t["PauseAfterMs"] for t in original] == [0, 0, 0], "Reset timing")
        check([t["PauseAfterMs"] for t in restored] == [150, 350, 0], "Restored timing")
        check([t["Clip"] for t in original] == selected[1:4], "Original turns preserved")
        check(len({mix, copy_mix, reset, selected[4]}) == 4, "Independent assemblies")
        parts = [take(index[key]) for key in selected[1:4]]
        files = sorted((root / "separate").rglob("*.wav"))
        check(len(files) == 3, "Three separate exports")
        for part, section, file in zip(parts, restored, files, strict=True):
            check(section["Clip"] not in selected, "Restored independent turn ID")
            same(part, take(index[section["Clip"]]), "Restored original PCM")
            same(part, read(file), "Separate WAV stays unpadded")
        timed = np.concatenate([parts[0], np.zeros(3307), parts[1], np.zeros(7718), parts[2]])
        for key in (mix, copy_mix):
            same(timed, take(index[key]), "Assembled PCM and inter-turn timing")
        for name in ("timed.wav", "timed-reopened.wav"):
            same(timed, read(folder / name), name)
        check(hashlib.sha256((timed * 32768).astype("<i2").tobytes()).hexdigest().upper() == digest,
              "Verified timed export hash")
        plain = np.concatenate(parts)
        same(plain, read(folder / "timed-reset.wav"), "No remaining added silence")
        same(plain, take(index[reset]), "Reset master")
        same(plain, read(folder / "turn-revised.wav"), "Original export retained")
        print(f"Timed {len(timed)} frames, gaps 3307 and 7718, reset {len(plain)} exact frames")
        return

    if mode == "turn":
        episode, left, middle, right, master, digest, other, old_middle, old_master = (
            folder / "turn-selection.txt"
        ).read_text(encoding="utf-8-sig").splitlines()
        index = {key: i for i, (key, _, _) in enumerate(rows)}
        check(len({left, middle, right, master, old_middle, old_master}) == 6, "Distinct turn and master IDs")
        with sqlite3.connect((lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True) as db:
            def pref(key):
                return db.execute("SELECT Value FROM Preferences WHERE Key=?", (key,)).fetchone()[0]

            check(pref("production/podcast/active") == episode and json.loads(pref(other)) == [],
                  "Episode switch did not attach the late result")
            turns = json.loads(pref(episode))
            check([t["Clip"] for t in turns] == [left, middle, right], "Selected turn order")
            check([t["Voice"] for t in turns] == ["en", "bilingual", "swara"], "Per-turn voices")
            check(json.loads(pref("assembled/" + episode))["Id"] == master, "Reopened assembly")
        check(rows[index[old_middle]][2] == rows[index[middle]][2] == turns[1]["Text"], "Unchanged guest script")
        check(sum(script == turns[1]["Text"] for _, _, script in rows) >= 3, "Late take saved separately")
        for name, guest, mix in (("original", old_middle, old_master), ("revised", middle, master),
                                 ("reopened", middle, master)):
            parts = [take(index[k]) for k in (left, guest, right)]
            samples = read(folder / ("turn-" + name + ".wav"))
            same(samples, np.concatenate(parts), name + " sample order and timing")
            same(samples, take(index[mix]), name + " saved episode")
            if name == "reopened":
                check(hashlib.sha256((samples * 32768).astype("<i2").tobytes()).hexdigest().upper() == digest,
                      "Reopened master checksum")
            print(f"{name} {list(map(len, parts))} -> {len(samples)} exact frames")
        return

    if mode == "loanwords":
        key, digest = (folder / "loanword-selection.txt").read_text(encoding="utf-8-sig").splitlines()
        project_id = (folder / "mixed-project.txt").read_text(encoding="utf-8-sig")
        script = "আজ আমি office থেকে ফিরেছি। আজ meeting-এর পর PIN ৩৪ ৫৬ দিন। আজ ৩–৫ km হাঁটব। আগে ticket দেখান। তারপর station-এ যাব। সময় লাগবে ২৫–৩০ মিনিট।"
        spoken = "আজ আমি অফিস থেকে ফিরেছি। আজ মিটিংয়ের পর পিন ৩৪ ৫৬ দিন। আজ তিন থেকে পাঁচ কিলোমিটার হাঁটব। আগে টিকিট দেখান। তারপর স্টেশনে যাব। সময় লাগবে পঁচিশ থেকে ত্রিশ মিনিট।"
        check(len(rows) == 2 and rows[0] == (key, "speech", script) and
              rows[1][2] == spoken, "Original text and Bengali control")
        with sqlite3.connect((lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True) as db:
            project = json.loads(db.execute(
                "SELECT Value FROM Preferences WHERE Key=?", ("project/" + project_id,)
            ).fetchone()[0])
            check(db.execute("SELECT Voice FROM Items ORDER BY Created").fetchall() ==
                  [("bilingual",), ("swara",)], "Independent mixed and Bengali projects")
        check(not project["Options"]["BengaliLoanwords"] and not project["Options"]["BengaliMixedForms"] and
              project["Script"] == script and
              project["Selected"] == key and project["Takes"] == [key], "Opted back out without changing take")
        samples = read(folder / "loanwords.wav")
        same(take(0), samples, "Restored selected loanword recording")
        check(hashlib.sha256((samples * 32768).astype("<i2").tobytes()).hexdigest().upper() == digest,
              "Original loanword render hash")
        reference = take(1)
        # Independent syntheses of the same phonemes have variable fine structure.
        check(len(samples) == len(reference), "Duration compared to Bengali control")
        correlation = np.corrcoef(samples, reference)[0, 1]
        print(f"Loanwords {len(samples)} exact export frames, Bengali control correlation {correlation:.5f}")
        check(correlation > 0.9, "Swara control waveform alignment")
        return

    if mode == "mixed":
        project_id = (folder / "mixed-project.txt").read_text(encoding="utf-8-sig")
        key, digest = (folder / "mixed-selection.txt").read_text(encoding="utf-8-sig").splitlines()
        script = ("আজ আমি office থেকে গাড়িতে করে বাড়ি ফিরেছি, চায়ের দাম BDT ২৫.৫০। Please call আমাকে tomorrow morning.\r"
                  "Weight 1,250.5 কেজির প্যাকেট এবং Distance 1,00,000 মিটারের পর গতি “৮০ km/h”, Limit (5 kg-এর) বেশি নয়, OTP: ১২৩ ৪৫৬ লিখুন।")
        with sqlite3.connect((lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True) as db:
            project = json.loads(db.execute(
                "SELECT Value FROM Preferences WHERE Key=?", ("project/" + project_id,)
            ).fetchone()[0])
            check(db.execute("SELECT Value FROM Preferences WHERE Key='active-project'").fetchone()
                  == (project_id,), "Active mixed project")
        check(rows == [(key, "speech", script)] and project["Script"] == script, "Original mixed script")
        check(project["Voice"] == "bilingual" and project["Selected"] == key and project["Takes"] == [key],
              "Reopened mixed selection")
        check(project["Options"]["Pause"] == 240 and project["Options"]["ParagraphPause"] == 510,
              "Retained independent pauses")
        samples = read(folder / "mixed-selected.wav")
        same(take(0), samples, "Mixed selected PCM")
        check(hashlib.sha256((samples * 32768).astype("<i2").tobytes()).hexdigest().upper() == digest,
              "Original mixed render hash")
        edges = np.diff(np.r_[0, samples == 0, 0])
        lengths = np.flatnonzero(edges < 0) - np.flatnonzero(edges > 0)
        gaps = lengths[lengths > 2205].tolist()
        print(f"Mixed {len(samples)} exact frames, pauses {gaps}")
        check(gaps == [22050 * ms // 1000 for ms in (240, 510)], "Separate sentence and paragraph pauses")
        return

    if mode == "titles":
        project_ids = (folder / "titles.txt").read_text(encoding="utf-8-sig").splitlines()
        checks = [
            ("swara", "ডা. মো. করিম এসেছেন। আজ ১০০ জন মানুষ এসেছেন। দূরত্ব ৫০০ মিটার।", 2),
            ("swara_m", "মো. হাসান ৩ কি.মি. হেঁটেছেন। তিনি ২০০টি বই এনেছেন।", 1),
        ]
        check(len(rows) == len(project_ids) == len(checks), "Two original readings")
        with sqlite3.connect((lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True) as db:
            for i, (voice, script, pauses) in enumerate(checks):
                key, kind, saved = rows[i]
                check(kind == "speech" and saved == script, "Original abbreviations")
                project = json.loads(db.execute(
                    "SELECT Value FROM Preferences WHERE Key=?", ("project/" + project_ids[i],)
                ).fetchone()[0])
                check(project["Script"] == script and project["Voice"] == voice, "Reopened draft")
                check(project["Selected"] == key and project["Takes"] == [key], "Selected take only")
                samples = read(folder / ("titles-" + voice + ".wav"))
                same(take(i), samples, voice + " selected PCM")
                edges = np.diff(np.r_[0, samples == 0, 0])
                lengths = np.flatnonzero(edges < 0) - np.flatnonzero(edges > 0)
                gaps = lengths[lengths > 2205].tolist()
                print(f"{voice} {len(samples)} exact frames, pauses {gaps}")
                check(gaps == [22050 * 420 // 1000] * pauses, voice + " sentence pauses")
        return

    if mode == "library-voice":
        a, b, mixed, female, male = (folder / "voice-choices.txt").read_text(
            encoding="utf-8-sig"
        ).splitlines()
        check(len(rows) == 3 and [row[0] for row in rows] == [mixed, female, male], "Three ordered takes")
        check(all(row[1] == "speech" for row in rows), "Only original speech")
        with sqlite3.connect((lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True) as db:
            def pref(key):
                return db.execute("SELECT Value FROM Preferences WHERE Key=?", (key,)).fetchone()[0]

            left, right = (json.loads(pref("project/" + key)) for key in [a, b])
            check(pref("active-project") == a, "Final mixed project")
            voices = db.execute("SELECT Voice FROM Items ORDER BY Created").fetchall()
        check(voices == [("bilingual",), ("swara",), ("swara_m",)], "Voice choices")
        check(left["Voice"] == "bilingual" and left["Options"]["Language"] == "Mixed", "Mixed settings")
        check(left["Takes"] == [mixed] and left["Selected"] == mixed, "Mixed selection")
        check(right["Voice"] == "swara_m" and right["Options"]["Language"] == "Bengali", "Bengali settings")
        check(right["Takes"] == [female, male] and right["Selected"] == male, "Bengali selection")
        check(right["Options"]["Pitch"] == 1 and right["Options"]["Speed"] == 1.1, "Delivery settings")
        check(right["Options"]["ProjectRules"] == "VJ=আমরা", "Pronunciation rule")
        check(rows[0][2] == left["Script"] == "আজ নদীর ধারে বৃষ্টি হচ্ছে। We will wait here.", "Mixed text")
        check(rows[1][2] == rows[2][2] == right["Script"] == "আজ VJ নদীর ধারে হাঁটব।", "Original text")
        signals = [take(i) for i in range(3)]
        check(not np.array_equal(signals[1], signals[2]), "Distinct Swara readings")
        same(signals[0], read(folder / "library-mixed.wav"), "Mixed export")
        same(signals[2], read(folder / "library-bengali.wav"), "Bengali export")
        print(f"Mixed, F, M frames: {[len(y) for y in signals]}. Two exact selected WAVs.")
        return

    if mode == "temperature":
        proof = (folder / "temperatures.txt").read_text(encoding="utf-8-sig").splitlines()
        check(len(rows) == 2 and [row[0] for row in rows] == proof, "Two ordered takes")
        check(all(row[1:] == ("speech", "আজ ঢাকায় তাপমাত্রা ৩২°C।") for row in rows), "Original script")
        with sqlite3.connect((lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True) as db:
            active = db.execute("SELECT Value FROM Preferences WHERE Key='active-project'").fetchone()[0]
            project = json.loads(db.execute(
                "SELECT Value FROM Preferences WHERE Key=?", ("project/" + active,)
            ).fetchone()[0])
            voices = db.execute("SELECT Voice FROM Items ORDER BY Created").fetchall()
        check(voices == [("swara",), ("swara_m",)], "Voice order")
        check(project["Selected"] == proof[-1] and project["Voice"] == "swara_m", "Reopened selection")
        first, second = take(0), take(1)
        check(not np.array_equal(first, second), "Different readings")
        same(second, read(folder / "temperature-selected.wav"), "Selected voice export")
        print(f"Swara F {len(first)} and M {len(second)} frames. Selected M matched exactly.")
        return

    if mode in ("batch30", "batch30-rules"):
        proof = (folder / "batch30.txt").read_text(encoding="utf-8-sig").splitlines()
        retained = dict(line.split() for line in proof[1:])
        changed = mode == "batch30-rules"
        size = 55 if changed else 30
        check(len(retained) == 25 and len(rows) == size, "Batch count")
        with sqlite3.connect((lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True) as db:
            def setting(name):
                return db.execute("SELECT Value FROM Preferences WHERE Key=?", (name,)).fetchone()[0]

            project = json.loads(setting("project/" + proof[0]))
            keys = project["Takes"]
            check(setting("active-project") == proof[0] and keys[-1] == project["Selected"], "Selected take")
            check(len(keys) == len(set(keys)) == size and keys[:25] == list(retained), "Prior IDs")
            check(not setting("pending-paragraph/" + proof[0]) and not setting("paragraph-retry/" + proof[0]),
                  "Retired batch markers")
            lines = project["Script"].splitlines()
            check(len(lines) == 30 and lines[0] == lines[6], "Repeated input")
            check(project["Options"]["ProjectRules"] == ("VJ=সুন্দর বিশাল বাগান" if changed else "VJ=নদী"),
                  "Project pronunciation dictionary")
            records = {row[0]: index for index, row in enumerate(rows)}
            check([rows[records[key]][2] for key in keys[-30:]] == lines, "Script order")
            frames = 0
            for key in keys:
                audio = take(records[key])
                actual = hashlib.sha256((audio * 32768).astype("<i2").tobytes()).hexdigest().upper()
                check(actual == setting("audio-pcm/" + key) == retained.get(key, actual), "Stored audio identity")
                if key in keys[-30:]:
                    frames += len(audio)
            if changed:
                check(not set(keys[-30:]).intersection(retained), "Stale rule reuse")
        same(audio, read(folder / "batch30-selected.wav"), "Last selected export")
        print(f"{size} unique files, {frames} frames in current batch, {len(audio)} exact exported frames")
        return
    if mode == "paragraph":
        proof = (folder / "paragraph-proof.txt").read_text(encoding="utf-8-sig").splitlines()
        project, first, last, other, expected, original = proof
        check(all(len(k) == 32 and all(c in "0123456789abcdef" for c in k)
                  for k in (first, last, other)), "Fixture IDs")
        check([r[0] for r in rows] == [first, last], "Original take IDs across restart")
        check([r[2] for r in rows] == ["ভোরের আলোয় পাখি ডাকে।", "We walked to the river."], "Script order")
        with sqlite3.connect((lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True) as db:
            def pref(name):
                return db.execute("SELECT Value FROM Preferences WHERE Key=?", (name,)).fetchone()[0]

            current = json.loads(pref("project/" + project))
            check(pref("active-project") == project and current["Selected"] == last, "Selected take")
            check(not pref("pending-paragraph/" + project) and not pref("paragraph-retry/" + project),
                  "Retired progress")
        a, b = take(0), take(1)
        for audio, checksum in ((a, original), (b, expected)):
            check(hashlib.sha256((audio * 32768).astype("<i2").tobytes()).hexdigest().upper() == checksum,
                  "Original PCM")
        same(a, read(lib / "audio" / (other + ".wav")), "Unrelated WAV retained")
        same(b, read(folder / "paragraph-selected.wav"), "Selected WAV after interruption")
        print(f"Original IDs retained, {len(a)} prior frames, {len(b)} exact recovered frames")
        return
    if mode == "rate":
        check(len(rows) == 6, "Three original speed pairs")
        for i, name in enumerate(("en", "swara", "bilingual")):
            a = 2 * i
            check(rows[a][1:] == rows[a + 1][1:] and rows[a][1] == "speech", "Matching script")
            slow, fast = take(a), take(a + 1)
            check(len(fast) < len(slow) * 0.95, name + " duration response")
            same(fast, read(folder / (name + "-fast.wav")), name + " selected faster reading")
            print(f"{name}: {len(slow)} to {len(fast)} frames, matching export")
        return
    if mode == "reading":
        key, target = (folder / "reading-proof.txt").read_text(encoding="utf-8-sig").splitlines()
        check(len(rows) == 1 and rows[0][:2] == (key, "speech"), "Original reading")
        source = take(0)
        with sqlite3.connect((lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True) as db:
            def value(name):
                return db.execute("SELECT Value FROM Preferences WHERE Key=?", (name,)).fetchone()[0]

            project = json.loads(value("project/" + value("active-project")))
            marks = json.loads(value("reading-marks/" + key))
            digest = value("audio-pcm/" + key)
        check(project["Selected"] == key == marks["Take"], "Reopened reading selection")
        check(len(rows[0][2]) == 4679 and rows[0][2].count("Next stop, Sylhet.") == 6, "Long script")
        check(len(source) == marks["Frames"] > 22050 * 240, "Whole recording length")
        actual = hashlib.sha256((source * 32768).astype("<i2").tobytes()).hexdigest().upper()
        check(actual == digest == marks["Pcm"], "Bookmark recording identity")
        first, second = marks["Points"]
        check(second["Frame"] == int(target) == first["Frame"] + 220500, "Exact ten-second step")
        check(second["Name"] == "নদীর ধারে · Sylhet" and first["Name"] == "First stop", "Names")
        same(source, read(folder / "long-selected.wav"), "Whole reading after a bookmark jump")
        print(f"Two bookmarks, frame {target}, {len(source)} exact exported frames")
        return
    if mode == "history":
        selected = (folder / "speech-ready.txt").read_text(encoding="utf-8-sig").strip()
        with sqlite3.connect(
            (lib / "library.db").resolve().as_uri() + "?mode=ro", uri=True
        ) as db:
            def pref(key):
                row = db.execute("SELECT Value FROM Preferences WHERE Key=?", (key,)).fetchone()
                check(row is not None, "Missing " + key)
                return row[0]

            active = pref("active-project")
            project = json.loads(pref("project/" + active))
            pair = json.loads(pref("take-pair/" + active))
            check(selected == project["Selected"] == pair["A"] != pair["B"], "Reopened selection")
            check(project["Takes"] == [selected, pair["B"]], "Original pair")
        source = take(next(i for i, row in enumerate(rows) if row[0] == selected))
        for suffix in ("aiff", "m4a"):
            check((folder / ("reopened." + suffix)).is_file(), suffix + " missing")
        exports(folder, "reopened", source)
        return
    if mode == "speaker":
        check([row[1] for row in rows] == [
            "speech", "reference", "cloned speech", "speech", "cloned speech", "dub"
        ], "Two reference lines and a source-model line")
        samples = read(folder / "Speaker.wav")
        same(samples, take(5), "Selected speaker dub")
        check(len(samples) == len(take(0)), "Original timeline length")
        previous = 0
        for start, end in [(0.25, 1.55), (2.0, 3.2), (3.6, 4.9)]:
            left, right = round(start * 22050), round(end * 22050)
            check(not np.any(samples[previous:left]), "Silence between speakers")
            check(np.std(samples[left:right]) > 0.001, "Audible line")
            previous = right
        check(not np.any(samples[previous:]), "Silent tail")
        print("Speaker dub", len(samples), "frames")
        return

    if mode == "pauses":
        check(len(rows) == 12, "Expected four exports per language")
        for offset, voice in enumerate(("swara", "en", "bilingual")):
            for i, (sentence, paragraph) in enumerate(((0, 0), (0, 400), (200, 0), (250, 550))):
                name = f"Pauses-{voice}-{sentence}-{paragraph}"
                samples = read(folder / (name + ".wav"))
                same(samples, take(4 * offset + i), name + " selected PCM")
                edges = np.flatnonzero(np.diff(np.r_[0, samples == 0, 0]))
                quiet = edges[1::2] - edges[::2]
                actual = quiet[quiet >= 1102].tolist()
                expected = [ms * 22050 // 1000 for ms in (sentence, paragraph) if ms]
                print(name, len(samples), actual)
                check(actual == expected, name + " silence")
                # Piper varies between independent renders. Compare against this take,
                # and check the frame budget inside the same inference in test_bilingual.
                if voice == "swara":
                    if i == 0:
                        base = len(samples)
                    check(len(samples) == base + sum(expected), name + " duration")
        return

    def numbered(titles, sources):
        parent = root / "section-check"
        if not parent.exists():
            return  # Historical runs predate separate file export.
        directories = list(parent.iterdir())
        check(len(directories) == 1, "One completed folder")
        paths = sorted(directories[0].iterdir())
        check([p.name for p in paths] == [
            f"{i:02} - {title}.wav" for i, title in enumerate(titles, 1)
        ], "Numbered export order and titles")
        for path, source in zip(paths, sources, strict=True):
            audio = read(path)
            same(audio, take(source), path.name)
            print(f"{path.name}: {len(audio)} exact frames")

    if mode == "insert":
        check([r[1] for r in rows] == ["speech", "speech", "edit"], "Revision items")
        check(rows[0][2] == " ".join([rows[1][2]] * 3), "Repeated sentence")
        lines = (folder / "checks.txt").read_text(encoding="utf-8-sig").splitlines()
        times, = [line.split()[1:] for line in lines if line.startswith("Interval ")]
        first, end = (round(float(t) * 22050) for t in times)
        original, passage, revision = [take(n) for n in range(3)]
        check(0 < first < first + len(passage) <= end < len(original), "Selected interval")
        same(revision, read(folder / "Revision.wav"), "Exported revision")
        same(original[:first], revision[:first], "Intact prefix")
        same(original[end:], revision[end:], "Intact suffix")
        check(not np.array_equal(original, revision), "Replacement changed the selection")
        ramp = round(0.005 * 22050)
        base = original[first:end] * 32768
        overlay = np.zeros_like(base)
        overlay[:len(passage)] = passage * 32768
        frame = np.arange(len(base))
        source_gain = 1 - np.minimum(1, np.minimum(frame, len(base) - 1 - frame) / ramp)
        passage_gain = np.clip(np.minimum(frame, len(passage) - 1 - frame) / ramp, 0, 1)
        expected = np.rint(base * source_gain + overlay * passage_gain)
        same(revision[first:end] * 32768, expected, "Retake, edge blends and silence")
        print(f"Revision: {len(revision)} frames, interval {first} to {end}, "
              f"retake {len(passage)}, spare {len(base) - len(passage)}, ramp {ramp}")
    elif mode == "words":
        check([r[1] for r in rows] == ["speech", "edit", "edit"], "Crop items")
        cue, = json.loads((folder / "Words.json").read_text(encoding="utf-8-sig"))
        check(cue["Text"].split()[3] == "নদী", "Selected word")
        starts = cue["WordStarts"]
        a, b = (round(starts[i] * 22050) for i in (3, 4))
        first = read(folder / "Word.wav")
        same(first, take(0)[a:b], "Word crop from original")
        same(first, take(1), "Saved word")
        left, right = (round(t * 22050) for t in (0.075, 0.335))
        second = read(folder / "Crop.wav")
        same(second, first[left:right], "Studio selection from saved word")
        same(second, take(2), "Saved crop")
        print(f"Word: {a} to {b}, {len(first)} exact frames")
        print(f"Studio: {left} to {right}, {len(second)} exact frames")
    elif mode == "pair":
        check(len(rows) == 3 and all(r[1] == "speech" and r[2] == rows[0][2] for r in rows), "Three matching scripts")
        exported = read(folder / "ComparisonB.wav")
        same(take(0), exported, "Selected B")
        check(not np.array_equal(take(1), exported), "A differs from B")
        check(not np.array_equal(take(2), exported), "Unselected take differs from B")
        print(f"Comparison B: {len(exported)} exact frames")
    elif mode == "book":
        check([r[1] for r in rows] == ["speech"] * 3 + ["audiobook"] * 2, "Book takes")
        for name, order, saved in (("Book", [0, 1, 2], 3), ("Reordered", [0, 2, 1], 4)):
            parts = [take(i) for i in order]
            audio = read(folder / (name + ".wav"))
            same(np.concatenate(parts), audio, name + " chapter order")
            same(take(saved), audio, name + " selected book")
            print(f"{name}: {list(map(len, parts))} -> {len(audio)} exact frames")
        numbered(["The crossing", "A message", "The ticket"], [0, 2, 1])
    elif mode == "noise":
        check(
            [r[1] for r in rows] == ["speech", "import", "edit", "edit"], "Noise copies"
        )
        kept = read(folder / "Clean.flac")
        residual = read(folder / "Residual.wav")
        same(kept, take(2), "Clean copy")
        same(residual, take(3), "Removed sound")
        noisy = take(1)
        same(kept + residual, noisy, "Noise reconstruction")
        clean = np.pad(take(0), 22050)

        def reduction(part):
            return 10 * np.log10(
                np.sum((noisy[part] - clean[part]) ** 2)
                / np.sum((kept[part] - clean[part]) ** 2)
            )

        tail = reduction(slice(-11025, None))
        words = reduction(slice(22050, -22050))
        check(tail > 4 and words > 1, "Noise reduction")
        print(
            f"Reconstructed {len(noisy)} frames, noise reduction {tail:.3f} dB, speech interval error reduction {words:.3f} dB"
        )
    elif mode == "bengali":
        check(rows[-1][2] == "প্রকল্পের অগ্রগতি নিয়ে কথা হবে।", "Selected text")
        exports(folder, "Passage", take(-1))
    elif mode == "dialogue":
        episodes = [("Dialogue", 1, 3), ("Revised", 4, 5)]
        if (folder / "Recovered.wav").exists():
            episodes.append(("Recovered", 6, 7))
        check(
            [r[1] for r in rows]
            == ["speech"] * 2 + ["speech", "podcast"] * len(episodes),
            "Episode takes",
        )
        for name, guest, saved in episodes:
            check(rows[1][2] == rows[guest][2], "Guest script")
            parts = [take(i) for i in (0, guest, 2)]
            audio = read(folder / (name + ".wav"))
            same(np.concatenate(parts), audio, name + " turn boundaries")
            same(take(saved), audio, name + " exported take")
            print(f"{name}: {list(map(len, parts))} -> {len(audio)} exact frames")
        numbered(["Host", "অতিথি", "Host"], [0, episodes[-1][1], 2])
    else:
        check(
            [i for i, r in enumerate(rows) if r[1] == "dub"] == [3, 5, 7],
            "Dub take order",
        )
        source = read(folder / "Clock.wav")
        same(source, take(0), "Clock source")
        first = None
        start, stop, second, end = [round(t * 22050) for t in (0.25, 1.9, 2.3, 4.4)]
        for name, saved in (("Dub", 3), ("Revised", 5), ("Recovered", 7)):
            audio = read(folder / (name + ".wav"))
            same(take(saved), audio, name + " selected take")
            check(len(audio) == len(source), name + " source duration")
            quiet = [audio[:start], audio[stop:second], audio[end:]]
            check(all(not np.any(x) for x in quiet), name + " leaked speech")
            check(
                np.std(audio[start:stop]) > 0.01 and np.std(audio[second:end]) > 0.01,
                name + " empty cue",
            )
            if first is None:
                first = audio
            else:
                same(first[:second], audio[:second], name + " retained first cue")
                check(
                    not np.array_equal(first[second:end], audio[second:end]),
                    name + " edited cue",
                )
            print(
                f"{name}: {len(audio)} frames, silent regions {list(map(len, quiet))}"
            )
        exports(folder, "Revised", take(5))
        same(read(folder / "Reading.wav"), take(8), "Remix reading")
        check(rows[8][2] == "আজ সভা।", "Remix source text")
        print(f"Reading: {len(take(8))} exact frames")
        if len(rows) > 9 or (folder / "Adjusted.wav").exists():
            check(len(rows) == 11 and rows[9][2] == rows[10][2], "Reading scripts")
            for index, name in [(9, "Adjusted"), (10, "Natural")]:
                samples = read(folder / (name + ".wav"))
                same(samples, take(index), name + " direct reading")
                print(f"{name}: {len(samples)} exact frames")
            check(len(take(9)) > len(take(10)), "Slower delivery and longer pause")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "mode", choices=("long-book", "audition", "timed", "turn", "loanwords", "mixed", "titles", "library-voice", "temperature", "batch30", "batch30-rules", "paragraph", "rate", "reading", "history", "speaker", "pauses", "bengali", "spoken", "dialogue", "noise", "book", "pair", "words", "insert", "backup", "productions")
    )
    parser.add_argument("preview", type=Path)
    parser.add_argument("--archive", type=Path)
    args = parser.parse_args()
    if args.mode == "productions":
        verify_productions(args.preview / "preview-data" / "voiceJibon")
    elif args.mode == "backup":
        if args.archive is None:
            parser.error("backup requires --archive")
        verify_script_backup(args.preview / "preview-data" / "voiceJibon", args.archive)
    else:
        verify(args.mode, args.preview)
