"""Compare a local Windows installation and ZIP with the trusted build folder."""

import hashlib
import json
import os
import zipfile
from pathlib import Path


def sha(stream):
    return hashlib.file_digest(stream, "sha256").hexdigest()


def check(condition, message):
    if not condition:
        raise ValueError(message)


def validate(artifacts, installed):
    portable = artifacts / "portable"
    manifest = json.loads((artifacts / "release.json").read_text("utf8"))
    expected = {f"voiceJibon-0.2.0-unsigned-x64.{ext}" for ext in ("msi", "zip")}
    check({f["name"] for f in manifest["files"]} == expected, "Unexpected package")
    for entry in manifest["files"]:
        path = artifacts / entry["name"]
        with path.open("rb") as stream:
            check(path.stat().st_size == entry["bytes"], "Package size mismatch")
            check(sha(stream) == entry["sha256"], "Package digest mismatch")
    files = {p.relative_to(portable) for p in portable.rglob("*") if p.is_file()}
    check(Path("voiceJibon.exe") in files, "Missing application")
    with zipfile.ZipFile(artifacts / "voiceJibon-0.2.0-unsigned-x64.zip") as archive:
        check(len(archive.namelist()) == len(files), "Unexpected ZIP contents")
        for name in sorted(files):
            target = installed / name
            check(
                target.resolve().is_relative_to(installed.resolve()),
                "Invalid destination",
            )
            with (
                (portable / name).open("rb") as source,
                target.open("rb") as copy,
                archive.open("voiceJibon/" + name.as_posix()) as compressed,
            ):
                check(
                    sha(source) == sha(copy) == sha(compressed), f"Mismatch in {name}"
                )
    return len(files)


if __name__ == "__main__":
    count = validate(
        Path("artifacts/v0.2.0"), Path(os.environ["LOCALAPPDATA"]) / "Programs/voiceJibon"
    )
    print(
        f"Verified both package digests and {count} installed, archived and portable files."
    )
