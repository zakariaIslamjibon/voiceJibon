"""Assemble a relocatable, isolated CPython runtime using the pinned local wheels."""

import argparse
import shutil
import sys
import zipfile
from importlib.metadata import distribution
from pathlib import Path

from packaging.requirements import Requirement

assert sys.platform == "win32" and sys.version_info[:2] == (3, 12)
parser = argparse.ArgumentParser()
parser.add_argument("--local-core", type=Path)
parser.add_argument("--models", type=Path)
args = parser.parse_args()
root = Path("artifacts/v0.2.1/portable/engine")
if args.local_core:
    output = args.local_core.resolve()
    if not output.is_relative_to(Path(".local").resolve()) or output.exists() or not args.models:
        parser.error("Use a new local directory and supply the approved starter model directory.")
    sys.path.insert(0, str(Path("ai-engine").resolve()))
    from core_packs import copy_packs

    copy_packs(args.models, output / "core-packs")
    for notice in ["LICENSE", "COPYRIGHT", "NOTICE", "THIRD_PARTY_NOTICES.md", "docs/Manual.md"]:
        shutil.copyfile(notice, output / Path(notice).name)
    root = output / "engine"
elif args.models:
    parser.error("Local starter packs are excluded from distribution builds.")
root.mkdir(parents=True, exist_ok=True)
base = Path(sys.base_prefix)
for name in [
    "python.exe",
    "python3.dll",
    "python312.dll",
    "vcruntime140.dll",
    "vcruntime140_1.dll",
    "LICENSE.txt",
]:
    shutil.copy2(base / name, root)
for f in (base / "DLLs").glob("*"):
    if f.suffix in (".pyd", ".dll") and not f.name.startswith(
        ("_tkinter", "tcl", "tk8")
    ):
        shutil.copy2(f, root)
with zipfile.ZipFile(root / "python312.zip", "w", zipfile.ZIP_DEFLATED) as archive:
    for f in (base / "Lib").rglob("*.py"):
        rel = f.relative_to(base / "Lib")
        if not set(rel.parts) & {
            "site-packages",
            "test",
            "tests",
            "idlelib",
            "ensurepip",
            "tkinter",
        }:
            archive.write(f, rel.as_posix())
(root / "python312._pth").write_text("python312.zip\n.\npackages\n", encoding="ascii")
for f in Path("ai-engine").glob("*.py"):
    if not f.name.startswith("test_") and f.name != "voicejibon_client.py":
        shutil.copy2(f, root)
seen = set()


def install(name):
    pkg = distribution(name)
    if pkg.name in seen:
        return
    seen.add(pkg.name)
    for dep in pkg.requires or []:
        req = Requirement(dep)
        if not req.marker or req.marker.evaluate():
            install(req.name)
    for path in pkg.files or []:
        if set(path.parts) & {
            "..",
            "__pycache__",
            "include",
            "tests",
            "test",
            "benchmarks",
        } or path.suffix in {
            ".onnx",
            ".safetensors",
            ".pt",
            ".pth",
            ".pyc",
            ".pyi",
            ".lib",
            ".pdb",
            ".h",
            ".hpp",
            ".obj",
        }:
            continue
        src = pkg.locate_file(path)
        if not src.is_file():
            continue
        dest = root / "packages" / path
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(src, dest)


for name in [
    "fastapi",
    "uvicorn",
    "websockets",
    "onnx",
    "piper-tts",
    "torch",
    "psutil",
    "soundfile",
    "safetensors",
    "pywhispercpp",
    "sherpa-onnx",
]:
    install(name)
shutil.copyfile(
    next(Path(".venv/Lib/site-packages/imageio_ffmpeg/binaries").glob("*.exe")),
    root.parent / "ffmpeg.exe",
)
print(sorted(seen))

# Keep DirectML in a private directory so the CPU runtime is always available.
dml = Path(".local/dml/onnxruntime")
if dml.is_dir():
    for source in dml.rglob("*"):
        relative = source.relative_to(dml)
        if (
            source.is_file()
            and not source.is_symlink()
            and (len(relative.parts) == 1 or relative.parts[0] == "capi")
            and source.suffix.lower() not in {".pyc", ".pdb", ".onnx"}
        ):
            target = root / "dml/onnxruntime" / relative
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(source, target)
