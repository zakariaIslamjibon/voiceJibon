"""Developer Python interface and CLI. Run from the source virtual environment."""

import argparse
import json
import os
import secrets
import shutil
import subprocess
import sys
import tempfile
import time
from contextlib import contextmanager
from pathlib import Path

import httpx
from catalog import MODELS


class Client:
    """Session-bound local job client. Construct with local_session()."""

    def __init__(self, http):
        self._http = http

    def health(self):
        return self._http.get("health").raise_for_status().json()

    def submit(self, text, *, voice="en", speed=1.0, pause=180, noncommercial=False):
        if not text.strip() or len(text) > 50000:
            raise ValueError("Enter between 1 and 50,000 characters.")
        if voice not in ("en", "bn", "auto", "swara", "swara_m"):
            raise ValueError("Use en, bn, auto, swara or swara_m.")
        if voice in ("bn", "auto") and not noncommercial:
            raise ValueError("MMS and Auto require noncommercial use.")
        if voice in ("bn", "auto") and speed != 1.0:
            raise ValueError("Use English or Tiny Swara for speed control.")
        data = {
            "text": text,
            "voice": voice,
            "speed": speed,
            "pause": pause,
            "noncommercial": noncommercial,
        }
        return self._http.post("jobs", json=data).raise_for_status().json()["id"]

    @staticmethod
    def _key(key):
        if len(key) != 32 or any(c not in "0123456789abcdef" for c in key):
            raise ValueError("Invalid job ID.")
        return key

    def status(self, key):
        return self._http.get("jobs/" + self._key(key)).raise_for_status().json()

    def cancel(self, key):
        return self._http.delete("jobs/" + self._key(key)).raise_for_status().json()

    def wait(self, key, timeout=600):
        deadline = time.monotonic() + timeout
        while True:
            job = self.status(key)
            if job["state"] == "done":
                return job
            if job["state"] in ("failed", "cancelled"):
                raise RuntimeError(job["error"] or job["state"])
            if time.monotonic() >= deadline:
                self.cancel(key)
                raise TimeoutError("Speech timed out. Cancellation requested.")
            time.sleep(0.15)

    def export(self, key, target):
        target = Path(target)
        if target.suffix.lower() != ".wav":
            raise ValueError("Use a .wav destination.")
        with self._http.stream("GET", "audio/" + self._key(key)) as response:
            response.raise_for_status()
            with tempfile.NamedTemporaryFile(dir=target.parent, delete=False) as f:
                temp = Path(f.name)
                try:
                    for chunk in response.iter_bytes():
                        f.write(chunk)
                    f.seek(0)
                    header = f.read(12)
                    if header[:4] != b"RIFF" or header[8:12] != b"WAVE":
                        raise ValueError("Invalid WAV response.")
                    f.close()
                    # Windows rename refuses an existing target.
                    if target.exists():
                        raise FileExistsError("The destination already exists.")
                    temp.rename(target)
                finally:
                    f.close()
                    temp.unlink(missing_ok=True)
        return target


@contextmanager
def local_session(packs=("en",), models=None):
    """Run one private local process with temporary data and selected model copies."""
    if models is None:
        models = Path(os.environ["LOCALAPPDATA"]) / "voiceJibon/models"
    with tempfile.TemporaryDirectory(prefix="voiceJibon-") as folder:
        dest = Path(folder) / "voiceJibon/models"
        dest.mkdir(parents=True)
        for pack in {"swara" if p == "swara_m" else p for p in packs}:
            if pack not in MODELS:
                raise ValueError("Unknown local model pack.")
            for name in MODELS[pack].files:
                source = Path(models) / name
                if source.is_file() and not source.is_symlink():
                    shutil.copyfile(source, dest / name)
        with subprocess.Popen(
            [sys.executable, "-B", str(Path(__file__).with_name("server.py"))],
            stdin=subprocess.PIPE,
            stdout=subprocess.PIPE,
            text=True,
            env=dict(os.environ, LOCALAPPDATA=folder),
        ) as process:
            try:
                token = secrets.token_hex(32)
                process.stdin.write(token + "\n")
                process.stdin.flush()
                port = int(process.stdout.readline())
                with httpx.Client(
                    base_url=f"http://127.0.0.1:{port}/v1/",
                    headers={"Authorization": "Bearer " + token},
                    trust_env=False,
                    follow_redirects=False,
                    timeout=60,
                ) as http:
                    yield Client(http)
            finally:
                process.stdin.close()
                try:
                    process.wait(15)
                except subprocess.TimeoutExpired:
                    process.kill()
                    process.wait()


def read_request(path):
    """Read a desktop speech handoff. No paths, personal profiles or model operations."""
    if path.stat().st_size > 650000:
        raise ValueError("Use a smaller request.")
    data = json.loads(path.read_text(encoding="utf-8-sig"))
    if not isinstance(data, dict) or set(data) != {
        "action",
        "voice",
        "text",
        "speed",
        "pause",
    }:
        raise ValueError("Expected a desktop speech request.")
    if data["action"] != "speech" or data["voice"] not in ("en", "swara", "swara_m"):
        raise ValueError("Choose Piper English or Tiny Swara.")
    if (
        not isinstance(data["text"], str)
        or not data["text"].strip()
        or len(data["text"]) > 50000
    ):
        raise ValueError("Check the speech text.")
    if type(data["speed"]) not in (int, float) or not 0.6 <= data["speed"] <= 1.6:
        raise ValueError("Check speech speed.")
    if type(data["pause"]) is not int or not 0 <= data["pause"] <= 3000:
        raise ValueError("Check pause duration.")
    return data


def main():
    parser = argparse.ArgumentParser(
        description="Render a UTF-8 text file using local voiceJibon models."
    )
    parser.add_argument("input", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument(
        "--voice", choices=["en", "bn", "auto", "swara", "swara_m"], default="en"
    )
    parser.add_argument("--speed", type=float, default=1.0)
    parser.add_argument("--pause", type=int, default=180, help="Pause in milliseconds")
    parser.add_argument(
        "--noncommercial",
        action="store_true",
        help="Confirm permitted noncommercial MMS use",
    )
    parser.add_argument(
        "--request",
        action="store_true",
        help="Read a desktop speech JSON file instead of a plain script",
    )
    args = parser.parse_args()
    try:
        if args.output.exists():
            raise FileExistsError("Select a new output file.")
        if args.request:
            if (
                args.noncommercial
                or args.voice != "en"
                or args.speed != 1
                or args.pause != 180
            ):
                raise ValueError("Use the settings from the request file.")
            request = read_request(args.input)
            text = request["text"]
            args.voice, args.speed, args.pause = (
                request["voice"],
                request["speed"],
                request["pause"],
            )
        else:
            if args.input.stat().st_size > 200004:
                raise ValueError("Use a smaller UTF-8 script.")
            text = args.input.read_text(encoding="utf-8-sig")
        packs = ("en", "bn") if args.voice == "auto" else (args.voice,)
        with local_session(packs) as session:
            key = session.submit(
                text,
                voice=args.voice,
                speed=args.speed,
                pause=args.pause,
                noncommercial=args.noncommercial,
            )
            try:
                session.wait(key)
                session.export(key, args.output)
                print(
                    json.dumps({"state": "done", "bytes": args.output.stat().st_size})
                )
            except KeyboardInterrupt:
                session.cancel(key)
                return 130
    except (ValueError, RuntimeError, OSError, httpx.HTTPError) as exc:
        parser.exit(1, f"Render failed. {exc}\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())
