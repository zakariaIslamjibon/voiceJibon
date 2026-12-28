import asyncio
import hashlib
import os
import platform
import queue
import secrets
import socket
import sys
import threading
import unicodedata
import uuid
from pathlib import Path
from typing import Annotated, Literal, TypedDict

import accelerator
import psutil
import uvicorn
from adapters import Studio
from catalog import MODELS, Problem, install, installed
from fastapi import FastAPI, HTTPException, Request, WebSocket
from fastapi.exceptions import RequestValidationError
from fastapi.responses import FileResponse, JSONResponse
from pydantic import (
    BaseModel,
    ConfigDict,
    Field,
    PrivateAttr,
    computed_field,
    model_validator,
)

Id = Annotated[str, Field(pattern=r"^[a-f0-9]{32}$")]


class Order(BaseModel):
    model_config = ConfigDict(extra="forbid", str_strip_whitespace=True)
    action: Literal[
        "speech", "train", "inspect", "transcribe", "install", "remove", "unload"
    ] = "speech"
    voice: Literal[
        "en",
        "bn",
        "auto",
        "tone",
        "asr",
        "asr_bn",
        "swara",
        "swara_m",
        "swara_mix",
        "bilingual",
        "bilingual_m",
    ] = "en"
    text: str = ""
    language: Literal["en", "bn", "auto"] = "auto"
    translate: bool = False
    bengali_hints: list[Annotated[str, Field(min_length=1, max_length=40)]] = Field(
        default_factory=list, max_length=24
    )
    trained: bool = False
    dataset: list[Id] = Field(default_factory=list, max_length=12)
    resume: bool = False
    epochs: int = Field(default=3, ge=1, le=100)
    rate: float = Field(default=0.0005, ge=0.00001, le=0.005)
    speed: float = Field(default=1, ge=0.6, le=1.6)
    pause: int = Field(default=180, ge=0, le=3000)
    paragraph_receipt: Id | None = None
    paragraph_pause: int | None = Field(default=None, ge=0, le=2000, strict=True)
    pitch: int = Field(default=0, ge=-3, le=3, strict=True)
    profile: Id | None = None
    source: Id | None = None
    # Only the desktop can prepare a short-lived private staging directory.
    conditioning: Id | None = None
    samples: list[Id] = Field(default_factory=list, max_length=6)
    consent: bool = False
    noncommercial: bool = False

    @model_validator(mode="after")
    def check(self):
        if self.bengali_hints:
            if self.action != "transcribe" or self.language != "bn" or self.translate:
                raise ValueError("Word hints require Bengali transcription.")
            terms = dict.fromkeys(unicodedata.normalize("NFC", w) for w in self.bengali_hints)
            for word in terms:
                if len(word) > 40 or not word[0].isalpha() or not all(
                    "\u0980" <= c <= "\u09ff" and unicodedata.category(c)[0] in "LM"
                    for c in word
                ):
                    raise ValueError("Enter individual Bengali words without punctuation.")
            self.bengali_hints = list(terms)
        if self.paragraph_receipt and (
            self.action != "speech" or self.profile or self.source or self.conditioning
            or self.trained or self.samples or self.dataset
        ):
            raise ValueError("Only original speech supports paragraph recovery.")
        if self.paragraph_pause is not None and (self.action != "speech" or self.source):
            raise ValueError("Paragraph pauses require a text reading.")
        if self.pitch and (
            self.action != "speech"
            or self.voice not in ("swara", "swara_m")
            or self.profile
            or self.source
            or self.conditioning
        ):
            raise ValueError("Pitch requires an original Tiny Swara voice.")
        if self.voice == "swara_mix" and not self.conditioning:
            raise ValueError()
        if self.voice in ("bilingual", "bilingual_m") and (
            self.action != "speech" or self.profile or self.source or self.conditioning
        ):
            raise ValueError()
        if (self.conditioning or self.samples) and (
            self.action != "speech"
            or not self.conditioning
            or not self.consent
            or not self.samples
            or self.trained
            or self.source
            or self.profile
            or len(set(self.samples)) != len(self.samples)
        ):
            raise ValueError()
        if self.action == "inspect" and not self.dataset:
            raise ValueError()
        if self.dataset and (
            self.action not in ("train", "inspect")
            or not self.consent
            or len(self.dataset) < 3
            or len(set(self.dataset)) != len(self.dataset)
            or self.dataset[0] != self.profile
        ):
            raise ValueError()
        if (self.trained or self.action == "train") and not (
            self.profile and self.consent
        ):
            raise ValueError()
        if self.action == "speech":
            if self.voice not in (
                "en",
                "bn",
                "auto",
                "swara",
                "swara_m",
                "swara_mix",
                "bilingual",
                "bilingual_m",
            ) or not (self.text or self.source):
                raise ValueError()
            if self.source and not self.profile or self.profile and not self.consent:
                raise ValueError()
            if self.voice in ("bn", "auto") and self.speed != 1:
                raise ValueError()
        elif self.action == "transcribe":
            if not self.source:
                raise ValueError()
        elif self.voice in ("auto", "swara_m") or (
            self.action == "install" and self.voice == "bn" and not self.noncommercial
        ):
            raise ValueError()
        return self


class TrainingFrame(TypedDict):
    phase: str
    epoch: int
    lastEpoch: int
    seconds: int | None


class Job(BaseModel):
    id: str
    state: str = "queued"
    progress: int = 0
    error: str | None = None
    cues: list[dict] | None = None
    acceleration: dict | None = None
    report: list[str] = Field(default_factory=list)
    metrics: list[dict] = Field(default_factory=list)
    _epoch_clock = PrivateAttr(default=None)

    @computed_field
    @property
    def training(self) -> TrainingFrame | None:
        clock = self._epoch_clock
        return clock.snapshot() if self.state == "running" and clock is not None else None


class Cancelled(Exception):
    pass


class Worker:
    def __init__(self, root, models):
        self.audio = root / "audio"
        self.audio.mkdir(exist_ok=True, parents=True)
        models.mkdir(exist_ok=True, parents=True)
        self.studio = Studio(models)
        self.jobs = {}
        self.cancel = set()
        self.queue = queue.Queue(maxsize=8)
        threading.Thread(target=self.work, daemon=True).start()

    def submit(self, order):
        if self.queue.full():
            raise HTTPException(429, "Queue full")
        if len(self.jobs) >= 256:
            del self.jobs[next(iter(self.jobs))]
        job = Job(id=uuid.uuid4().hex)
        self.jobs[job.id] = job
        self.queue.put_nowait((job, order))
        return job

    def work(self):
        while True:
            job, order = self.queue.get()
            try:
                self.run(job, order)
            except Cancelled:
                job.state = "cancelled"
            except Exception as exc:  # noqa: BLE001 - isolate failed native inference jobs
                job.error = (
                    str(exc)
                    if isinstance(exc, Problem)
                    else (
                        "Download failed. Check the network, available space and retry."
                        if order.action == "install"
                        else "Render failed. Check the input, free space and model installation."
                    )
                )
                job.state = "failed"
            finally:
                self.cancel.discard(job.id)
                self.queue.task_done()
                del order

    def run(self, job, order):
        def tick(p):
            if job.id in self.cancel:
                raise Cancelled()
            job.progress = min(99, p)

        tick(0)
        job.state = "running"
        key = order.voice
        root = self.studio.root
        if order.dataset:
            from speaker import train_speaker

            if order.action == "inspect":
                train_speaker(self.studio, self.audio, order, job, tick)
            else:
                accelerator.train_with_recovery(
                    train_speaker, self.studio, self.audio, order, job, tick
                )
        elif order.action == "train":
            from training import train

            accelerator.train_with_recovery(
                train,
                self.studio,
                self.audio / (order.profile + ".wav"),
                order,
                job,
                tick,
            )
        elif order.action == "transcribe":
            from recognition import recognize

            job.cues = recognize(
                self.studio,
                self.audio / (order.source + ".wav"),
                order,
                tick,
                lambda: job.id in self.cancel,
            )
        elif order.conditioning:
            from conditioning import render_private

            render_private(self.studio, self.audio.parent, order, tick)
        elif order.action == "speech":
            tmp = self.audio / (job.id + ".partial")
            try:
                self.studio.render(order, tmp, tick)
                tick(99)
                # Publish the proof before the WAV. Neither text nor a voice sample belongs in it.
                receipt = None
                if order.paragraph_receipt:
                    token = order.paragraph_receipt
                    with tmp.open("rb") as data:
                        checksum = hashlib.file_digest(data, "sha256").hexdigest().upper()
                    tick(99)
                    path = self.audio / (token + ".paragraph")
                    with path.open("x", encoding="ascii") as proof:
                        proof.write(f"{token}:{job.id}:{checksum}")
                    receipt = path
                try:
                    tick(99)
                    tmp.replace(tmp.with_suffix(".wav"))
                except BaseException:
                    if receipt:
                        receipt.unlink(missing_ok=True)
                    raise
            finally:
                tmp.unlink(missing_ok=True)
        else:
            self.studio.cache.pop(key, None)
            if order.action == "install":
                install(root, key, tick)
            elif order.action == "remove":
                for name, digest in MODELS[key].files.items():
                    from catalog import valid

                    if valid(root / name, digest):
                        (root / name).unlink()
        job.acceleration = accelerator.status()
        job.progress = 100
        job.state = "done"


def create(root, token, models=None):
    app = FastAPI(title="voiceJibon", version="0.2.1", docs_url=None, redoc_url=None)
    worker = Worker(root, models or root / "models")

    def authorized(headers):
        return "origin" not in headers and secrets.compare_digest(
            headers.get("authorization", "").encode(), b"Bearer " + token.encode()
        )

    @app.middleware("http")
    async def authenticate(req: Request, call_next):
        if not authorized(req.headers):
            return JSONResponse({"detail": "Unauthorized"}, 401)
        return await call_next(req)

    @app.exception_handler(RequestValidationError)
    async def invalid(req, exc):
        return JSONResponse({"detail": "Invalid parameters, consent or text."}, 422)

    @app.get("/v1/health")
    def health():
        system = f"{platform.machine()}   •   {os.cpu_count()} logical cores   •   {psutil.virtual_memory().total / 2**30:.1f} GB RAM   •   {psutil.disk_usage(str(root)).free / 2**30:.1f} GB free"
        return {
            "device": system,
            "acceleration": accelerator.status(),
            "models": [
                {
                    "id": k,
                    "name": m.name,
                    "license": m.license,
                    "mb": m.mb,
                    "installed": installed(worker.studio.root, k),
                }
                for k, m in MODELS.items()
            ],
        }

    @app.post("/v1/jobs", status_code=202)
    async def enqueue(order: Order) -> Job:
        return worker.submit(order)

    @app.get("/v1/jobs/{key}")
    async def query(key: Id) -> Job:
        if key not in worker.jobs:
            raise HTTPException(404, "Unknown job")
        return worker.jobs[key]

    @app.delete("/v1/jobs/{key}")
    async def cancel(key: Id) -> Job:
        job = await query(key)
        if job.state in ("running", "queued"):
            worker.cancel.add(key)
        return job

    @app.get("/v1/audio/{key}")
    def audio(key: Id):
        path = worker.audio / (key + ".wav")
        if not path.is_file() or path.is_symlink():
            raise HTTPException(404)
        return FileResponse(path, media_type="audio/wav")

    @app.websocket("/v1/events/{key}")
    async def events(ws: WebSocket, key: str):
        if not authorized(ws.headers) or key not in worker.jobs:
            return await ws.close(code=1008)
        await ws.accept()
        job = worker.jobs[key]
        while True:
            await ws.send_json(job.model_dump())
            if job.state not in ("queued", "running"):
                return await ws.close()
            await asyncio.sleep(0.25)

    return app


if __name__ == "__main__":
    token = sys.stdin.readline().strip()
    if len(token) < 32:
        sys.exit(1)
    root = Path(os.environ["LOCALAPPDATA"]) / "voiceJibon"
    if os.environ.get("VJ_CORE_STARTER") == "1":
        from core_packs import first_start

        first_start(root, Path(__file__).resolve().parent.parent / "core-packs")
    app = create(root, token)
    sock = socket.socket()
    sock.bind(("127.0.0.1", 0))
    sock.listen()
    server = uvicorn.Server(
        uvicorn.Config(
            app, access_log=False, log_level="critical", ws="websockets-sansio"
        )
    )

    def monitor():
        sys.stdin.read()
        server.should_exit = True

    threading.Thread(target=monitor, daemon=True).start()
    print(sock.getsockname()[1], flush=True)
    server.run(sockets=[sock])
