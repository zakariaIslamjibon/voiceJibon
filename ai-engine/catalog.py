"""Immutable source revisions. Model files are never executable plug-ins."""

import hashlib
import shutil
import urllib.request
from dataclasses import dataclass
from pathlib import Path
from tempfile import NamedTemporaryFile


@dataclass(frozen=True)
class Model:
    name: str
    license: str
    mb: int
    path: str
    files: dict[str, str]


EN = "en_US-ljspeech-medium.onnx"
VOCABULARY_SHA256 = "8edb5b3ef2587207c86cc3966f3f729ec3845250d3b040e5ba916ce935fcae2b"
MODELS = {
    "swara": Model(
        "Tiny Swara  ·  Bengali female and male",
        "Xeven7 • Apache-2.0 • AI4Bharat Rasa data CC BY 4.0 • see notices",
        9,
        "Xeven7/tiny-swara/resolve/9432a340c46249c8acae4ff4b062d46b9cbd1991",
        {
            "swara.onnx": "f3080233715cf22ebf519cfc1f81a8ebe4c937c0cdce0285b2cf51998c64eabb",
            "swara-config.json": "874e6125e316306b8d6cd45ad2829bbdb1f2f0db16159b0f93f3881353bd1835",
            "swara-inventory.json": "ac19dcd4fbd16daa9d6a446ebc99ee560c554072cf4d6f124479da12beb2f34e",
        },
    ),
    "asr_bn": Model(
        "Bangla Zipformer  ·  Bengali transcription",
        "SayedShaun • CC BY-SA 4.0 • INT8 • see model and data terms",
        74,
        "SayedShaun/bangla-zipformer-onnx/resolve/d3698b7410692c27d99592235fca2bfa824d0940",
        {
            "bn_encoder.onnx": "43d5bdfc8e956c8137b8652fca347a4deb8ae6742cc0a2840db47c02a5c4cd4a",
            "bn_decoder.onnx": "a183a765346a050c8577dc947cb96e69beecb8a83a73ebef48ad0cdd387e18df",
            "bn_joiner.onnx": "bd9d5b3a02b0550fc09e55f222dce6ac72d38396b5c5087c462d67d0cb840fb4",
            "bn_tokens.txt": VOCABULARY_SHA256,
        },
    ),
    "asr": Model(
        "Whisper Tiny  ·  Speech to text",
        "OpenAI • MIT • multilingual Q5",
        33,
        "ggerganov/whisper.cpp/resolve/5359861c739e955e79d9a303bcbc70fb988958b1",
        {
            "ggml-tiny-q5_1.bin": "818710568da3ca15689e31a743197b520007872ff9576237bda97bd1b469c3d7"
        },
    ),
    "en": Model(
        "LJ Speech  ·  English (US)",
        "Piper • MIT repository / public domain data",
        64,
        "rhasspy/piper-voices/resolve/c6f97394e50f7b497d4c739188a49a0f1b532767/en/en_US/ljspeech/medium",
        {
            EN: "6f52a751e2349abe7a76735eb09dc1875298c77ea2342ffd2fef79ff81b87f22",
            EN
            + ".json": "141d612cc0a95ed7efc1ca936b845c2364967f2e9217c5dbfcf69fc4d6c65860",
        },
    ),
    "bn": Model(
        "MMS  ·  Bengali",
        "Meta • CC BY-NC 4.0 • noncommercial use only",
        115,
        "naklitechie/mms-tts-bn-ONNX/resolve/8e6501cf9a255dcdb83a1c1a28d6fb7d95957fd1",
        {
            "model.onnx": "476fbc3fe414637ea21d82d2e5ebc743a486fa64c490203f2bf8adbefbf714a7",
            "vocab.json": "f6835e0c24b81eed0db2740dd70a490af6870106d076289ae018cff2cdc5e8ab",
        },
    ),
    "tone": Model(
        "OpenVoice V2  ·  Voice cloning",
        "MyShell • MIT • reference conditioning",
        132,
        "Miyauel/openvoice-v2-onnx/resolve/c09fab220395c805cd5f4c785e2716a0d7243995",
        {
            "tone_encoder.onnx": "48792fdb95ee11599bdf4d3651373a049f2663ee53596027527ffcc6ba3e030f",
            "tone_converter.onnx": "8d03607f8657844f42fed754a2b1488313acf3a33af071ce2413c53f79bf5f6f",
        },
    ),
}


class Problem(Exception):
    """Only these reviewed messages may reach clients."""


def valid(path: Path, digest):
    if path.is_file() and not path.is_symlink():
        with path.open("rb") as f:
            return hashlib.file_digest(f, "sha256").hexdigest() == digest
    return False


def installed(root, key):
    return all(valid(root / name, d) for name, d in MODELS[key].files.items())


def install(root, key, tick):
    m = MODELS[key]
    if shutil.disk_usage(root).free < (m.mb + 10) * 1000000:
        raise Problem("Free up disk space before installing this model.")
    total = 0
    for name, digest in m.files.items():
        dst = root / name
        if valid(dst, digest):
            total += dst.stat().st_size
            continue
        remote = name
        if key == "swara":
            remote = (
                "onnx/tiny-swara-int8.onnx"
                if name == "swara.onnx"
                else name.removeprefix("swara-")
            )
        if key == "asr_bn":
            remote = (
                "tokens.txt"
                if name == "bn_tokens.txt"
                else "int8/" + name.removeprefix("bn_")
            )
        url = f"https://huggingface.co/{m.path}/{remote}"
        with NamedTemporaryFile(dir=root, delete=False, suffix=".part") as temp:
            tmp = Path(temp.name)
        try:
            with urllib.request.urlopen(url, timeout=60) as src, tmp.open("wb") as out:
                while block := src.read(262144):
                    total += len(block)
                    if total > m.mb * 1000000:
                        raise Problem("Unexpected model size.")
                    out.write(block)
                    tick(min(98, total // (m.mb * 10000)))
            if not valid(tmp, digest):
                raise Problem("Model integrity check failed. Retry the download.")
            tmp.replace(dst)
        finally:
            tmp.unlink(missing_ok=True)
