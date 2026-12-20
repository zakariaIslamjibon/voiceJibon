"""Experimental speaker-specific OpenVoice decoder fine-tuning.

The frozen converter produces pre-output activations for self-reconstruction.
Train only the final 32 x 7 convolution against the reference STFT magnitudes.
"""

import numpy as np
import soundfile as sf
from catalog import Problem, installed
from safetensors.numpy import load_file, save_file

WEIGHT = "model.dec.conv_post.weight"


def graph(root):
    import onnx

    if not installed(root, "tone"):
        raise Problem("Repair OpenVoice before fine-tuning.")
    g = onnx.load(root / "tone_converter.onnx", load_external_data=False)
    weight = next(w for w in g.graph.initializer if w.name == WEIGHT)
    return g, weight


def adapted(root, path):
    import onnx
    from adapters import session

    if not path.is_file() or path.stat().st_size > 65536:
        raise Problem("No valid trained checkpoint for this profile.")
    w = load_file(path)["weight"]
    if w.shape != (1, 32, 7) or not np.isfinite(w).all():
        raise Problem("Invalid checkpoint.")
    g, weight = graph(root)
    weight.CopyFrom(onnx.numpy_helper.from_array(w.astype("float32"), WEIGHT))
    return session(g.SerializeToString())


def train(studio, reference, order, job, tick):
    import onnx
    import torch
    from adapters import session, spectrum

    torch.set_num_threads(4)
    tone = studio.load("tone")
    g, weight = graph(studio.root)
    start = onnx.numpy_helper.to_array(weight).copy()
    conv = next(n for n in g.graph.node if WEIGHT in n.input)
    output = conv.input[0]
    g.graph.output.append(
        onnx.helper.make_tensor_value_info(
            output, onnx.TensorProto.FLOAT, [1, 32, None]
        )
    )
    activations = session(g.SerializeToString())
    del g
    y, sr = sf.read(reference, frames=22050 * 30, dtype="float32")
    if sr != 22050 or y.ndim != 1:
        raise Problem("Use a mono reference recorded in the app.")
    size = 22016
    clips = [
        c
        for c in np.array_split(y[: len(y) // size * size], max(1, len(y) // size))
        if len(c) == size and np.std(c) > 0.005
    ]
    if len(clips) < 5:
        raise Problem(
            "Record 8–25 seconds with at least five voiced seconds for training."
        )
    examples = []
    identity = tone.reference(reference)
    windows = [torch.hann_window(n) for n in (256, 1024)]

    def features(wave):
        return [
            torch.log1p(
                10
                * torch.stft(
                    wave.reshape(-1), len(win), window=win, return_complex=True
                ).abs()
            )
            for win in windows
        ]

    for i, clip in enumerate(clips):
        tick(40 * i // len(clips))
        spec = spectrum(clip)
        feed = {
            "spec": spec.transpose(0, 2, 1),
            "lengths": np.array([spec.shape[1]], np.int64),
            "source": identity,
            "target": identity,
            "tau": np.zeros(1, np.float32),
        }
        hidden = activations.run([output], feed)[0]
        examples.append((torch.from_numpy(hidden), features(torch.from_numpy(clip))))
    heldout = examples[::5]
    train_set = [e for i, e in enumerate(examples) if i % 5]
    path = reference.with_suffix(".safetensors")
    base = torch.from_numpy(start)
    params = base.clone()
    offset = 0
    if order.resume and path.exists():
        state = load_file(path)
        params = torch.from_numpy(state["weight"])
        offset = int(state["epoch"].item())
    params.requires_grad_(True)

    def loss(example):
        x, expected = example
        pred = torch.tanh(torch.nn.functional.conv1d(x, params, padding=3))
        return (
            sum(
                (a - b).abs().mean()
                for a, b in zip(features(pred), expected, strict=True)
            )
            / 2
        )

    for epoch in range(order.epochs):
        total = 0
        for i, example in enumerate(train_set):
            tick(
                40
                + 59 * (epoch * len(train_set) + i) // (order.epochs * len(train_set))
            )
            value = loss(example)
            total += value.item()
            value.backward()
            with torch.no_grad():
                grad = params.grad
                params.sub_(order.rate * grad / grad.norm().clamp_min(0.001))
                params.copy_(base + (params - base).clamp(-0.01, 0.01))
                params.grad = None
        with torch.no_grad():
            val = sum(loss(e).item() for e in heldout) / len(heldout)
        if not np.isfinite(total + val):
            raise Problem("Unstable loss. Retry with a lower learning rate.")
        number = offset + epoch + 1
        temp = path.with_suffix(".pending")
        save_file(
            {
                "weight": params.detach().numpy(),
                "epoch": np.array([number]),
                "validation": np.array([val]),
            },
            str(temp),
        )
        temp.replace(path)
        job.metrics.append(
            {"epoch": number, "loss": total / len(train_set), "validation": val}
        )
