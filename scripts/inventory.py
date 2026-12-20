"""Create a CycloneDX inventory including development dependencies and notices."""

import importlib.metadata as md
import json
import os
import shutil
from pathlib import Path

out = Path("artifacts/v0.2.0/portable")
notices = out / "licenses"
notices.mkdir(exist_ok=True)
components = []
seen = set()


def component(ecosystem, name, version):
    key = f"pkg:{ecosystem}/{name.lower()}@{version.replace('+', '%2B')}"
    if key not in seen:
        components.append(
            {
                "type": "library",
                "name": name,
                "version": version,
                "purl": key,
                "bom-ref": key,
            }
        )
        seen.add(key)


def copy(path, dest):
    dest.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(path, dest)


for package in md.distributions():
    name = package.metadata["Name"]
    component("pypi", name, package.version)
    for path in package.files or []:
        if any(
            s in path.name.lower()
            for s in ("license", "copying", "notice", "copyright")
        ) and path.suffix.lower() in ("", ".txt", ".md", ".rst"):
            src = package.locate_file(path)
            if src.is_file():
                copy(src, notices / "python" / name / ("-".join(path.parts[-3:])))
nuget = Path(os.getenv("NUGET_PACKAGES", Path.home() / ".nuget/packages"))
lock = json.loads(
    Path("src/VoiceJibon.Desktop/packages.lock.json").read_text(encoding="utf8")
)
for deps in lock["dependencies"].values():
    for name, info in deps.items():
        version = info["resolved"]
        component("nuget", name, version)
        base = nuget / name.lower() / version
        for path in base.glob("*"):
            if path.is_file() and any(
                s in path.name.lower()
                for s in ("license", "copying", "notice", "copyright")
            ):
                copy(path, notices / "nuget" / name / path.name)
component("generic", "ffmpeg", "9.0.2")
if (out / "engine/dml/onnxruntime").exists():
    component("pypi", "onnxruntime-directml", "1.24.4")
component("generic", "CPython", ".".join(map(str, os.sys.version_info[:3])))
copy(Path(os.sys.base_prefix) / "LICENSE.txt", notices / "python" / "CPython.txt") if (
    Path(os.sys.base_prefix) / "LICENSE.txt"
).is_file() else None
doc = {
    "bomFormat": "CycloneDX",
    "specVersion": "1.5",
    "version": 1,
    "metadata": {
        "component": {"type": "application", "name": "voiceJibon", "version": "0.2.0"}
    },
    "components": sorted(components, key=lambda c: c["purl"]),
}
(out / "sbom.cdx.json").write_text(json.dumps(doc, indent=2), encoding="utf8")
for name in [
    "LICENSE",
    "COPYRIGHT",
    "NOTICE",
    "THIRD_PARTY_NOTICES.md",
    "TRADEMARK.md",
    "SECURITY.md",
    "docs/Manual.md",
    "docs/Training.md",
    "docs/Acceleration.md",
]:
    copy(Path(name), out / Path(name).name)
