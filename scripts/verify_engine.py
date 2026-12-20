"""Test actual packaged models in a private temporary folder."""

import os
import secrets
import shutil
import subprocess
import sys
import tempfile
import time
from pathlib import Path

import httpx

with tempfile.TemporaryDirectory() as folder:
    data = Path(folder) / "voiceJibon"
    models = Path(os.environ["LOCALAPPDATA"]) / "voiceJibon/models"
    if models.exists():
        shutil.copytree(models, data / "models")
    for turn in range(2):
        proc = subprocess.Popen(
            [sys.argv[1], "-B", str(Path(sys.argv[1]).with_name("server.py"))],
            env=dict(os.environ, LOCALAPPDATA=folder),
            stdin=subprocess.PIPE,
            stdout=subprocess.PIPE,
            text=True,
        )
        try:
            token = secrets.token_hex(32)
            proc.stdin.write(token + "\n")
            proc.stdin.flush()
            port = int(proc.stdout.readline())
            with httpx.Client(
                base_url=f"http://127.0.0.1:{port}/v1/", trust_env=False, timeout=30
            ) as c:
                assert c.get("health").status_code == 401
                c.headers["Authorization"] = "Bearer " + token
                info = c.get("health").raise_for_status().json()
                keys = {m["id"] for m in info["models"] if m["installed"]}
                print("Verified", keys, flush=True)

                def run(**order):
                    job = c.post("jobs", json=order).raise_for_status().json()
                    for _ in range(1200):
                        job = c.get("jobs/" + job["id"]).raise_for_status().json()
                        if job["state"] not in ("queued", "running"):
                            break
                        time.sleep(0.2)
                    print(order.get("action", "speech"), job, flush=True)
                    assert job["state"] == "done"
                    if order.get("action", "speech") == "speech":
                        assert c.get("audio/" + job["id"]).content[:4] == b"RIFF"
                    return job["id"]

                if turn and "en" in keys:
                    ref = run(
                        text="Your voice. Your freedom. The sun rises above the river and the birds begin to sing. "
                        * 2
                    )
                    if "bn" in keys:
                        run(
                            text="আমাদের গ্রামে একটি নদী আছে।",
                            voice="bn",
                            noncommercial=True,
                        )
                    if "asr" in keys:
                        run(action="transcribe", source=ref, language="en")
                    if "tone" in keys:
                        run(action="train", profile=ref, consent=True, epochs=1)
                        run(
                            text="The day is bright and clear.",
                            profile=ref,
                            trained=True,
                            consent=True,
                        )
        finally:
            proc.stdin.close()
            proc.wait(15)
            assert proc.returncode == 0
