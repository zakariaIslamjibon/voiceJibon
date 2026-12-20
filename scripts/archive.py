"""Build the unsigned portable archive and verify the ZIP."""

import zipfile
from pathlib import Path

artifacts = Path("artifacts/v0.2.0")
root = artifacts / "portable"
target = artifacts / "voiceJibon-0.2.0-unsigned-x64.zip"
for required in [
    "App.xbf",
    "MainWindow.xbf",
    "Design.xbf",
    "voiceJibon.pri",
    "voiceJibon.exe",
    "ffmpeg.exe",
    "engine/python.exe",
    "sbom.cdx.json",
]:
    assert (root / required).is_file(), required
with zipfile.ZipFile(
    target, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=2
) as z:
    for p in sorted(root.rglob("*")):
        if not p.is_file():
            continue
        if p.suffix.lower() in {
            ".onnx",
            ".safetensors",
            ".pth",
            ".pt",
            ".db",
            ".pem",
            ".pfx",
            ".flac",
            ".wav",
            ".ogg",
            ".mp3",
            ".bin",
            ".pdb",
        } and p.relative_to(root).as_posix() not in {
            "engine/packages/certifi/cacert.pem",
            "engine/packages/distutils-precedence.pth",
        }:
            raise ValueError("Review payload " + str(p))
        z.write(p, "voiceJibon/" + p.relative_to(root).as_posix())
with zipfile.ZipFile(target) as z:
    assert z.testzip() is None
    print(len(z.namelist()), "files passed CRC checks")
