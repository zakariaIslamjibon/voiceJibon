"""Experimental speaker-specific OpenVoice decoder fine-tuning.

The frozen converter produces pre-output activations for self-reconstruction.
Train only the final 32 x 7 convolution against the reference STFT magnitudes.
"""

import hashlib
import math
import statistics
import time

import numpy as np
import soundfile as sf
from catalog import Problem, installed

WEIGHT = "model.dec.conv_post.weight"


class EpochClock:
    """Estimate only timed epochs of the current attempt, including validation and saving."""

    def __init__(self, offset, epochs, now=time.monotonic):
        self.now = now
        self.end = offset + epochs
        self.samples = []
        self.frame = None

    def begin(self, number):
        recent = self.samples[-3:]
        typical = None
        if len(recent) == 3 and min(recent) > 0 and max(recent) <= min(recent) * 1.4:
            typical = statistics.median(recent)
        self.frame = (number, self.now(), typical, "Updating weights")

    def phase(self, label):
        self.frame = (*self.frame[:3], label)

    def completed(self):
        self.samples.append(self.now() - self.frame[1])
        self.frame = None

    def snapshot(self):
        # The HTTP and event readers observe a single immutable worker snapshot.
        frame = self.frame
        if frame is None:
            return None
        number, started, typical, label = frame
        elapsed = self.now() - started
        seconds = None
        if typical and 0 <= elapsed <= typical * 1.5:
            remaining = typical * (self.end - number + 1) - elapsed
            if remaining >= 1:
                seconds = math.ceil(remaining)
        return {"phase": label, "epoch": number, "lastEpoch": self.end, "seconds": seconds}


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
    from speaker import bindings, read_state

    state = read_state(path)
    g, weight = graph(root)
    active = bindings(g) if "speaker" in state else {"weight": weight}
    for name, w in active.items():
        w.CopyFrom(onnx.numpy_helper.from_array(state[name], w.name))
    return session(g.SerializeToString()), state.get("speaker")


def reference_samples(reference):
    if reference.is_symlink() or not reference.is_file():
        raise Problem("Missing reference recording.")
    samples, rate = sf.read(reference, frames=22050 * 30, dtype="float32")
    if rate != 22050 or samples.ndim != 1 or not np.isfinite(samples).all():
        raise Problem("Use valid mono audio at 22,050 Hz.")
    digest = hashlib.sha256(samples.astype("<f4", copy=False).tobytes()).digest()
    return samples, np.frombuffer(digest, dtype=np.uint8).copy()


def resume_reference(path, signature):
    from speaker import read_state

    state = read_state(path)
    if "speaker" in state:
        raise Problem("Choose multi-take training to resume this checkpoint.")
    if "reference" in state and not np.array_equal(state["reference"], signature):
        raise Problem("Resume requires the original training audio. Restore it or start a new run.")
    return state


def train(studio, reference, order, job, tick):
    import accelerator
    import onnx
    from speaker import HeldOutAudio, publish

    y, signature = reference_samples(reference)
    path = reference.with_suffix(".safetensors")
    state = resume_reference(path, signature) if order.resume else None
    device = accelerator.training_backend()
    import torch
    from adapters import session, spectrum

    torch.set_num_threads(4)
    job.report = ["Weight updates  ·  " + accelerator.training_device]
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
    activations = session(g.SerializeToString(), allow_gpu=False)
    del g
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
    # Use the same PCM snapshot for the identity and the training examples.
    if np.std(y[:22050 * 25]) < 0.003:
        raise Problem("Use at least two seconds of clear mono speech at 22,050 Hz.")
    identity = tone.embedding(spectrum(y[:22050 * 25]))
    windows = [torch.hann_window(n, device=device) for n in (256, 1024)]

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
        examples.append(
            (
                torch.from_numpy(hidden).to(device),
                features(torch.from_numpy(clip).to(device)),
            )
        )
    heldout = examples[::5]
    train_set = [e for i, e in enumerate(examples) if i % 5]
    base = torch.from_numpy(start).to(device)
    params = base.clone()
    offset = 0
    if state is not None:
        if "reference" not in state:
            job.report.append("Older checkpoint  ·  original training audio cannot be verified.")
        params = torch.from_numpy(state["weight"]).to(device)
        offset = int(state["epoch"].item())
    params.requires_grad_(True)

    def loss(example, diagnostics=None):
        x, expected = example
        pred = torch.tanh(torch.nn.functional.conv1d(x, params, padding=3))
        if diagnostics is not None:
            diagnostics.add(pred.detach().cpu().numpy())
        return (
            sum(
                (a - b).abs().mean()
                for a, b in zip(features(pred), expected, strict=True)
            )
            / 2
        )

    def evaluate():
        with torch.no_grad():
            diagnostics = HeldOutAudio()
            total = 0
            for item in heldout:
                tick(job.progress)
                total += loss(item, diagnostics).item()
            return total / len(heldout), diagnostics

    initial, baseline = evaluate()
    job.report.append(f"Starting validation loss  ·  {initial:.5f}")
    job.report.append("Before training  ·  " + baseline.describe())
    clock = job._epoch_clock = EpochClock(offset, order.epochs)
    for epoch in range(order.epochs):
        clock.begin(offset + epoch + 1)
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
        clock.phase("Checking validation audio")
        val, diagnostics = evaluate()
        diagnostics.require_usable()
        if not np.isfinite(total + val):
            raise Problem("Unstable loss. Retry with a lower learning rate.")
        number = offset + epoch + 1
        metric = {
            "epoch": number, "loss": total / len(train_set), "validation": val,
            "peak": diagnostics.peak, "nearFullPercent": diagnostics.near_full_percent,
            "quietWindows": diagnostics.quiet, "windows": diagnostics.windows,
        }
        if not np.array_equal(reference_samples(reference)[1], signature):
            raise Problem("Reference audio changed during training. The last checkpoint was kept.")
        tick(job.progress)
        clock.phase("Saving checkpoint")
        publish(
            path,
            {
                "weight": params.detach().cpu().numpy(),
                "epoch": np.array([number]),
                "validation": np.array([val]),
                "reference": signature,
            },
            [*job.metrics, metric],
            [],
        )
        job.metrics.append(metric)
        clock.completed()
    job.report.append(diagnostics.describe())
