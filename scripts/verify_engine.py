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
    models = Path(
        os.environ.get(
            "VJ_MODELS", Path(os.environ["LOCALAPPDATA"]) / "voiceJibon/models"
        )
    )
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
                    if order.get("language") == "bn":
                        assert any(
                            "অ" <= ch <= "হ"
                            for cue in job["cues"]
                            for ch in cue["text"]
                        )
                    if (
                        order.get("action") == "train"
                        and os.environ.get("VJ_CUDA_TESTS") == "1"
                    ):
                        assert job["acceleration"]["training"] == "CUDA"
                    if order.get("action", "speech") == "speech":
                        assert c.get("audio/" + job["id"]).content[:4] == b"RIFF"
                    return job["id"]

                if turn and "swara" in keys:
                    for name in ("swara", "swara_m"):
                        rendered = run(
                            text="আমি আজ ২৫ টাকা দিয়ে একটি বই কিনেছি।",
                            voice=name,
                            speed=1.05,
                        )
                        if "asr_bn" in keys:
                            run(action="transcribe", source=rendered, language="bn")
                if turn and "en" in keys:
                    ref = run(
                        text="Your voice. Your freedom. The sun rises above the river and the birds begin to sing. "
                        * 2
                    )
                    if "bn" in keys:
                        bengali = run(
                            text="আমাদের গ্রামে একটি নদী আছে।",
                            voice="bn",
                            noncommercial=True,
                        )
                        if "asr_bn" in keys:
                            run(action="transcribe", source=bengali, language="bn")
                    if "asr" in keys:
                        run(action="transcribe", source=ref, language="en")
                    if "tone" in keys:
                        dataset = []
                        if os.environ.get("VJ_MULTITAKE") == "1":
                            dataset = [
                                ref,
                                run(
                                    text="On a winter morning the first train entered the station, and the silver bell sounded twice."
                                ),
                                run(
                                    text="Please collect the books from the table and set them beside the wooden door before you go outside."
                                ),
                            ]
                        run(
                            action="train",
                            profile=ref,
                            dataset=dataset,
                            consent=True,
                            epochs=1,
                        )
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
