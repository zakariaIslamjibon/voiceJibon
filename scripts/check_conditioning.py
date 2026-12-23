"""Opt-in local qualification with generated speech and installed model packs."""

import json
import os
import shutil
import subprocess
import sys
import threading
import time
import uuid
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "ai-engine"))
import accelerator
import numpy as np
import psutil
import soundfile as sf
from catalog import installed
from server import Job, Order, Worker

SCRIPTS = [
    "আজকের সকালটা অনেক সুন্দর। নদীর পাশে বসে পাখির ডাক শুনছি।",
    "আমার নাম জাকির। আমি বাংলাদেশে বসবাস করি।",
    "আগামী শুক্রবার সকাল দশটায় আমাদের একটি গুরুত্বপূর্ণ সভা অনুষ্ঠিত হবে।",
    "আজকের temperature প্রায় ৩০ ডিগ্রি।",
    "ঢাকা, চট্টগ্রাম, সিলেট, রাজশাহী, খুলনা, বরিশাল, রংপুর ও ময়মনসিংহ।",
    "Today the river is quiet. The ferry leaves at eight.",
]


def qualify(models, out):
    for key in ("tone", "swara", "en"):
        if not installed(models, key):
            raise RuntimeError("Missing verified pack " + key)
    out.mkdir(parents=True, exist_ok=False)
    worker = Worker(out, models)
    process = psutil.Process()
    for index, phrase in enumerate(
        [
            "বহুদূরে মাঠের পাশে ছোট্ট একটি গ্রাম। শিশুরা খেলছে।",
            "আমাদের বাগানে লাল গোলাপ ফুটেছে। আজ আকাশ খুব পরিষ্কার।",
        ]
    ):
        target = out / f"reference{index}.wav"
        worker.studio.render(
            Order(text=phrase, voice="swara_m"), target, lambda _: None
        )
        print(target.name, sf.info(target).duration, flush=True)
    worker.studio.cache.clear()
    print(accelerator.status(), flush=True)
    start_cpu = sum(process.cpu_times()[:2])
    start = time.monotonic()
    stop = threading.Event()
    memory = []

    def monitor():
        while not stop.is_set():
            used = None
            if accelerator.ENABLED:
                raw = subprocess.check_output(
                    [
                        "nvidia-smi",
                        "--query-gpu=memory.used",
                        "--format=csv,noheader,nounits",
                    ],
                    creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0),
                )
                used = int(raw.splitlines()[0])
            memory.append((process.memory_info().rss / 2**20, used))
            stop.wait(0.2)

    thread = threading.Thread(target=monitor, daemon=True)
    thread.start()
    cases = SCRIPTS + [" ".join([SCRIPTS[0], SCRIPTS[2], SCRIPTS[4]] * 4)]
    if accelerator.ENABLED:
        cases = cases[:1]
    for index, text in enumerate(cases):
        key = uuid.uuid4().hex
        folder = out / "voice-staging" / key
        folder.mkdir(parents=True)
        (folder / "active").touch()
        ids = []
        for n in range(2):
            ids.append(uuid.uuid4().hex)
            shutil.copyfile(out / f"reference{n}.wav", folder / (ids[-1] + ".wav"))
        voice = {3: "swara_mix", 5: "en"}.get(index, "swara")
        if index == 0:
            worker.studio.render(
                Order(text=text, voice=voice), out / "source.wav", lambda _: None
            )
        order = Order(
            voice=voice, text=text, consent=True, conditioning=key, samples=ids
        )
        job = Job(id=uuid.uuid4().hex)
        t = time.monotonic()
        worker.run(job, order)
        seconds = time.monotonic() - t
        assert job.state == "done" and not worker.studio.cache
        result = out / f"sample{index + 1}.wav"
        (folder / "normalized.wav").rename(result)
        wave, rate = sf.read(result)
        assert len(wave) > 22050 and rate == 22050 and np.std(wave) > 0.001
        if index == 0:
            assert not np.array_equal(wave, sf.read(out / "source.wav")[0])
        print(
            json.dumps(
                {
                    "case": index + 1,
                    "chars": len(text),
                    "seconds": round(seconds, 3),
                    "audio": round(len(wave) / rate, 3),
                    "rms": round(float(np.std(wave)), 5),
                    "near_full": int(np.sum(abs(wave) > 0.995)),
                    "device": job.acceleration,
                }
            ),
            flush=True,
        )
    stop.set()
    thread.join(4)
    elapsed = time.monotonic() - start
    print(
        "wall, CPU core seconds, peak RSS MiB, final RSS MiB, system GPU MiB first/peak",
        round(elapsed, 2),
        round(sum(process.cpu_times()[:2]) - start_cpu, 2),
        round(max(x[0] for x in memory), 1),
        round(process.memory_info().rss / 2**20, 1),
        memory[0][1],
        max((x[1] or 0) for x in memory),
    )


def readback(models, out):
    """Compare automatic Bengali readbacks on synthetic evaluation cases only."""
    from adapters import Studio
    from recognition import recognize
    from test_roundtrip import distance, words

    studio = Studio(models)
    for index in [0, 1, 2, 4]:
        phrase = SCRIPTS[index]
        base = out / f"base{index + 1}.wav"
        if not base.exists():
            studio.render(Order(text=phrase, voice="swara"), base, lambda _: None)
        values = []
        for sample in [base, out / f"sample{index + 1}.wav"]:
            cues = recognize(
                studio,
                sample,
                Order(text=phrase, language="bn"),
                lambda _: None,
                lambda: False,
            )
            transcript = " ".join(c["text"] for c in cues)
            values.append((distance(words(phrase), words(transcript)), transcript))
        print(index + 1, len(words(phrase)), values, flush=True)


if __name__ == "__main__":
    action = readback if "--readback" in sys.argv else qualify
    action(Path(os.environ["VJ_MODELS"]), Path(sys.argv[1]))
