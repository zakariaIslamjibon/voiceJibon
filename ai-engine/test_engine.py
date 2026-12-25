import json
import os
import secrets
import time
from pathlib import Path

import numpy as np
import pytest
import soundfile as sf
from adapters import chunks
from catalog import installed
from fastapi.testclient import TestClient
from server import create
from starlette.websockets import WebSocketDisconnect


@pytest.fixture
def api(tmp_path):
    token = secrets.token_hex(32)
    client = TestClient(
        create(
            tmp_path,
            token,
            Path(os.environ["VJ_MODELS"]) if "VJ_MODELS" in os.environ else None,
        )
    )
    client.headers["Authorization"] = "Bearer " + token
    return client


def test_security(api):
    assert api.get("/v1/health", headers={"Authorization": "bad"}).status_code == 401
    assert (
        api.get("/v1/health", headers={"Origin": "https://example.com"}).status_code
        == 401
    )
    for payload in [
        {},
        {"text": " "},
        {"voice": "bad", "text": "private"},
        {"text": "private", "profile": "a" * 32},
        {"text": "x", "consent": True, "profile": "../etc"},
        {"action": "install", "voice": "bn"},
    ]:
        r = api.post("/v1/jobs", json=payload)
        assert r.status_code == 422 and "private" not in r.text
    assert api.get("/v1/audio/bad").status_code == 422


def test_session_boundary(tmp_path):
    auth = {"Authorization": "Bearer session-a"}
    with TestClient(create(tmp_path, "session-a"), headers=auth) as client:
        key = client.post("/v1/jobs", json={"text": "a test"}).json()["id"]
        for headers in (
            {"Origin": "https://example.com"},
            {"Authorization": "Bearer session-b"},
        ):
            with (
                pytest.raises(WebSocketDisconnect) as denial,
                client.websocket_connect("/v1/events/" + key, headers=headers),
            ):
                pytest.fail("Unexpected WebSocket access")
            assert denial.value.code == 1008
        for endpoint in ("jobs/", "audio/"):
            assert client.get("/v1/" + endpoint + "b" * 32).status_code == 404
        assert client.delete("/v1/jobs/" + "b" * 32).status_code == 404
        assert client.get("/v1/audio/" + key).status_code == 404


def test_hash(tmp_path):
    (tmp_path / "model.onnx").write_bytes(b"corrupt")
    assert not installed(tmp_path, "bn")


def test_chunks():
    assert [s[0] for s in chunks("Hello বিশ্ব।", "auto")] == ["en", "bn"]
    assert max(len(s) for _, s in chunks("word " * 1000, "en")) <= 210


def test_missing(tmp_path):
    api = TestClient(create(tmp_path, "abc"), headers={"Authorization": "Bearer abc"})
    key = api.post("/v1/jobs", json={"text": "test"}).json()["id"]
    with api.websocket_connect("/v1/events/" + key) as ws:
        while (event := ws.receive_json())["state"] in ("running", "queued"):
            pass
        assert event["state"] == "failed"
    assert not list((tmp_path / "audio").iterdir())


@pytest.mark.skipif(
    "VJ_MODELS" not in os.environ, reason="requires all three verified models"
)
def test_real(api, tmp_path):
    assert {
        x["id"] for x in api.get("/v1/health").json()["models"] if x["installed"]
    } >= {"en", "bn", "tone", "asr"}

    def speak(**payload):
        start = time.monotonic()
        key = api.post("/v1/jobs", json=payload).json()["id"]
        while (j := api.get("/v1/jobs/" + key).json())["state"] in (
            "queued",
            "running",
        ):
            time.sleep(0.1)
            assert time.monotonic() - start < 180
        assert j["state"] == "done", j
        assert (
            api.get("/v1/audio/" + key, headers={"Range": "bytes=0-43"}).status_code
            == 206
        )
        y, sr = sf.read(tmp_path / "audio" / (key + ".wav"))
        print(
            payload.get("voice", "en"),
            "tone" if payload.get("profile") else "",
            round(len(y) / sr, 2),
            "s in",
            round(time.monotonic() - start, 2),
        )
        assert sr == 22050 and len(y) > 11025 and np.std(y) > 0.001
        return key

    en = speak(
        text="The river flows gently through the city. Your voice, your freedom."
    )
    trans = api.post(
        "/v1/jobs", json={"action": "transcribe", "source": en, "language": "en"}
    ).json()
    for _ in range(300):
        time.sleep(0.1)
        trans = api.get("/v1/jobs/" + trans["id"]).json()
        if trans["state"] not in ("running", "queued"):
            break
    print(trans)
    assert trans["state"] == "done" and "river" in str(trans["cues"]).lower()
    bn = speak(
        voice="bn",
        text="আমার সোনার বাংলা। আজ সকালে নদীর ধারে পাখিরা গান গাইছে।",
        noncommercial=True,
    )
    speak(voice="auto", text="আজ সকাল ৮ টা। Good morning, everyone.", noncommercial=True)
    speak(text="A small bird is singing in the trees.", profile=bn, consent=True)
    speak(source=en, profile=bn, consent=True)
    long_clip = speak(
        text="The green trees along the quiet river are home to many small birds. " * 10
    )
    for resume in [False, True]:
        r = api.post(
            "/v1/jobs",
            json={
                "action": "train",
                "profile": long_clip,
                "consent": True,
                "epochs": 1,
                "resume": resume,
            },
        ).json()
        for _ in range(1200):
            time.sleep(0.1)
            r = api.get("/v1/jobs/" + r["id"]).json()
            if r["state"] not in ("queued", "running"):
                break
        print(r)
        assert r["state"] == "done" and r["metrics"][0]["epoch"] == 1 + int(resume)
        metric = r["metrics"][0]
        assert 0 < metric["peak"] <= 1 and 0 <= metric["nearFullPercent"] <= 100
        assert 0 <= metric["quietWindows"] < metric["windows"]
        assert any(line.startswith("Held-out audio") for line in r["report"])
    # Replace a single PCM sample in the synthetic reference under the same ID.
    # A rejected resume must leave the trained checkpoint and its backup intact.
    reference = tmp_path / "audio" / (long_clip + ".wav")
    weights = reference.with_suffix(".safetensors")
    backup = reference.with_suffix(".previous.safetensors")
    originals = reference.read_bytes(), weights.read_bytes(), backup.read_bytes()
    try:
        with sf.SoundFile(reference, mode="r+") as audio:
            audio.write(np.array([0.5], dtype="float32"))
        rejected = api.post("/v1/jobs", json={
            "action": "train", "profile": long_clip, "consent": True, "epochs": 1, "resume": True
        }).raise_for_status().json()
        for _ in range(300):
            time.sleep(0.1)
            rejected = api.get("/v1/jobs/" + rejected["id"]).json()
            if rejected["state"] not in ("queued", "running"):
                break
        assert rejected["state"] == "failed" and "original training audio" in rejected["error"]
        assert (weights.read_bytes(), backup.read_bytes()) == originals[1:]
    finally:
        reference.write_bytes(originals[0])
    speak(
        text="This is a test of the adapted decoder.",
        profile=long_clip,
        consent=True,
        trained=True,
    )
    key = api.post("/v1/jobs", json={"text": "Hello world. " * 100}).json()["id"]
    api.delete("/v1/jobs/" + key)
    for _ in range(100):
        if api.get("/v1/jobs/" + key).json()["state"] == "cancelled":
            break
        time.sleep(0.1)
    else:
        pytest.fail("cancel timeout")
    assert not (tmp_path / "audio" / (key + ".wav")).exists()


def test_saved_openapi_matches_local_engine(tmp_path):
    document = Path(__file__).resolve().parents[1] / "docs/openapi.json"
    assert json.loads(document.read_text(encoding="utf8")) == create(tmp_path, "temporary").openapi()


if __name__ == "__main__":
    import tempfile

    with tempfile.TemporaryDirectory() as tmp:
        Path("docs/openapi.json").write_text(
            json.dumps(create(Path(tmp), "temporary").openapi(), indent=2) + "\n",
            encoding="utf8",
        )
