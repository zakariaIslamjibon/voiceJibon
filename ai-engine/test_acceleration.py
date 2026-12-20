"""Offline CPU recovery test and optional on-device DirectML and CUDA checks."""

import json
import os
import time
from collections import Counter
from pathlib import Path

import accelerator
import numpy as np
import pytest
from adapters import Studio, spectrum
from onnx import TensorProto, helper


def test_directml_recovery(monkeypatch):
    value = helper.make_tensor_value_info("x", TensorProto.FLOAT, [1])
    result = helper.make_tensor_value_info("result", TensorProto.FLOAT, [1])
    graph = helper.make_graph(
        [helper.make_node("Relu", ["x"], ["result"])], "recovery", [value], [result]
    )
    model = helper.make_model(
        graph, ir_version=9, opset_imports=[helper.make_opsetid("", 17)]
    )
    monkeypatch.setattr(accelerator, "requested", True)
    monkeypatch.setattr(accelerator, "fallback", False)
    monkeypatch.setattr(accelerator, "last_device", "CPU")
    original = accelerator.native

    def unavailable(path, gpu):
        if gpu:
            raise RuntimeError("GPU unavailable")
        return original(path, False)

    monkeypatch.setattr(accelerator, "native", unavailable)
    session = accelerator.Session(model.SerializeToString())
    assert accelerator.status()["fallback"]
    assert session.run(None, {"x": np.array([-4], np.float32)})[0].item() == 0


@pytest.mark.skipif(
    os.environ.get("VJ_GPU_TESTS") != "1", reason="Explicit GPU qualification only"
)
def test_dml_operators(tmp_path, monkeypatch):
    assert accelerator.requested
    options = accelerator.ort.SessionOptions

    def profiled():
        opt = options()
        opt.enable_profiling = True
        opt.profile_file_prefix = str(tmp_path / f"ops-{time.time_ns()}")
        return opt

    monkeypatch.setattr(accelerator.ort, "SessionOptions", profiled)
    studio = Studio(Path(os.environ["VJ_MODELS"]))
    en = studio.load("en")
    tone = studio.load("tone")

    def measure(name, call):
        start = time.monotonic()
        result = call()
        print(name, round(time.monotonic() - start, 4), result.shape, flush=True)
        assert np.isfinite(result).all() and np.std(result) > 0.001
        return result

    for _ in range(2):
        signal = measure(
            "English",
            lambda: next(
                en.render(
                    "The first train leaves the station before seven in the morning.", 1
                )
            ),
        )
        spec = spectrum(signal)
        target = measure("Embedding", lambda spec=spec: tone.embedding(spec))
        measure("Conversion", lambda x=signal, t=target: tone.apply(x, t))
    assert not accelerator.fallback
    assert not tone.encoder.gpu
    tone.encoder.model.end_profiling()
    for session in (en.voice.session, tone.converter):
        profile = Path(session.model.end_profiling())
        counts = Counter(
            e.get("args", {}).get("provider", "")
            for e in json.loads(profile.read_text("utf8"))
        )
        print(counts, flush=True)
        assert counts["DmlExecutionProvider"] > 0
