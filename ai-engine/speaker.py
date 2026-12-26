"""Multi-take speaker adaptation for the pinned OpenVoice V2 converter."""

import hashlib
import json
import shutil
import uuid
from dataclasses import dataclass

import numpy as np
import soundfile as sf
from catalog import Problem
from safetensors import SafetensorError
from safetensors.numpy import load_file, save_file
from training import WEIGHT, EpochClock, graph

# Last two convolutions of residual branch 11, followed by the output projection.
SHAPES = {
    "first": (32, 32, 11),
    "first_bias": (32,),
    "second": (32, 32, 11),
    "second_bias": (32,),
    "weight": (1, 32, 7),
}
SIZE = 22016
RATE = 22050


@dataclass
class HeldOutAudio:
    """Summarize decoded validation windows without retaining any audio."""

    windows: int = 0
    quiet: int = 0
    near_full: int = 0
    samples: int = 0
    peak: float = 0.0

    def add(self, wave):
        if wave.size == 0 or not np.isfinite(wave).all():
            raise Problem(
                "The validation audio is empty or invalid. No new checkpoint was saved."
            )
        absolute = np.abs(wave)
        self.windows += 1
        self.quiet += int(np.std(wave) <= 0.005)
        self.near_full += int(np.count_nonzero(absolute >= 0.999))
        self.samples += int(wave.size)
        self.peak = max(self.peak, float(absolute.max()))

    @property
    def near_full_percent(self):
        return 100 * self.near_full / self.samples

    def require_usable(self):
        if self.windows == self.quiet:
            raise Problem(
                "All validation windows are quiet. The last checkpoint was kept. Check the recordings and learning rate."
            )

    def describe(self):
        warning = (
            "  ·  Review audio" if self.quiet or self.near_full_percent > 1 else ""
        )
        return (
            f"Held-out audio  ·  peak {self.peak:.3f}  ·  {self.near_full_percent:.3f}% near full scale"
            f"  ·  {self.quiet}/{self.windows} quiet windows{warning}"
        )


def inspect(audio, ids, tick):
    """Hold out the last take, never a random slice from a training take."""
    records = []
    hashes = set()
    digest = hashlib.sha256()
    for index, key in enumerate(ids):
        tick(index * 5 // len(ids))
        path = audio / (key + ".wav")
        if path.is_symlink() or not path.is_file():
            raise Problem(f"Recording {index + 1} is missing.")
        with sf.SoundFile(path) as f:
            if (
                f.channels != 1
                or f.samplerate != RATE
                or not 5 * RATE <= len(f) <= 120 * RATE
            ):
                raise Problem(
                    f"Recording {index + 1} needs 5–120 seconds of mono audio at 22,050 Hz."
                )
            signal = f.read(dtype="float32")
        if not np.isfinite(signal).all():
            raise Problem(f"Recording {index + 1} has invalid samples.")
        fingerprint = hashlib.sha256(signal.tobytes()).digest()
        if fingerprint in hashes:
            raise Problem(f"Recording {index + 1} duplicates a previous take.")
        hashes.add(fingerprint)
        digest.update(fingerprint)
        clipping = float(np.mean(np.abs(signal) >= 0.999))
        frames = signal[: len(signal) // SIZE * SIZE].reshape(-1, SIZE)
        energy = np.std(frames, axis=1)
        voiced = frames[energy > 0.005]
        if len(voiced) < 4 or clipping > 0.01:
            raise Problem(
                f"Recording {index + 1} is too quiet or clipped. Record again."
            )
        if len(voiced) > 8:
            voiced = voiced[np.linspace(0, len(voiced) - 1, 8, dtype=int)]
        records.append(
            (
                voiced,
                f"Take {index + 1}  ·  {len(signal) / RATE:.1f} s  ·  {len(voiced)} windows  ·  {100 * clipping:.2f}% at full scale  ·  {100 * np.mean(energy <= 0.005):.0f}% quiet",
            )
        )
    return records, np.frombuffer(digest.digest(), dtype=np.uint8).copy()


def bindings(g):
    params = {"weight": WEIGHT}
    for prefix, suffix in (("first", "1.2"), ("second", "2.2")):
        conv = next(
            n for n in g.graph.node if n.name == f"/dec/resblocks.11/convs{suffix}/Conv"
        )
        params[prefix] = conv.input[1]
        params[prefix + "_bias"] = conv.input[2]
    tensors = {w.name: w for w in g.graph.initializer}
    return {k: tensors[v] for k, v in params.items()}


def read_state(path):
    if path.is_symlink() or not path.is_file() or path.stat().st_size > 256000:
        raise Problem("Checkpoint missing or invalid.")
    try:
        state = load_file(path)
        shapes = SHAPES if "speaker" in state else {"weight": SHAPES["weight"]}
        for key, shape in shapes.items():
            value = state[key]
            if (
                value.shape != shape
                or value.dtype != np.float32
                or not np.isfinite(value).all()
            ):
                raise Problem("Invalid decoder parameters.")
        if "speaker" in state:
            speaker = state["speaker"]
            if (
                speaker.shape != (1, 256, 1)
                or not np.isfinite(speaker).all()
                or speaker.dtype != np.float32
            ):
                raise Problem("Invalid speaker embedding.")
        if not 0 < int(state["epoch"].item()) <= 100000:
            raise Problem("Invalid epoch.")
        return state
    except (KeyError, ValueError, TypeError, OverflowError, SafetensorError) as exc:
        raise Problem("Invalid checkpoint.") from exc


def _history(path, prior, tmp, metrics, takes):
    """Commit the report first. Only the digest of a real checkpoint selects it."""
    history = path.with_suffix(".history.json")
    pending = path.with_suffix(".history.pending")
    if history.is_symlink() or pending.is_symlink():
        raise Problem("Invalid checkpoint history location.")

    def digest(file):
        with file.open("rb") as stream:
            return hashlib.file_digest(stream, "sha256").hexdigest()

    entries = {}
    if history.exists():
        try:
            if history.stat().st_size > 256000:
                raise ValueError
            saved = json.loads(history.read_bytes())
            if not isinstance(saved, dict):
                raise TypeError
        except (ValueError, TypeError, RecursionError) as exc:
            raise Problem(
                "Back up the damaged checkpoint history before training."
            ) from exc
        # Both files must remain readable if publication stops before rotation.
        for old in (path, prior):
            if old.exists() and (key := digest(old)) in saved:
                entries[key] = saved[key]
    entries[digest(tmp)] = {"metrics": metrics, "takes": takes}
    data = json.dumps(entries, allow_nan=False, separators=(",", ":")).encode()
    if len(data) > 256000:
        raise Problem("Checkpoint history is too large.")
    try:
        pending.write_bytes(data)
        pending.replace(history)
    finally:
        pending.unlink(missing_ok=True)


def publish(path, state, metrics, takes):
    tmp = path.with_suffix(".pending")
    prior = path.with_suffix(".previous.safetensors")
    backup = path.with_suffix(".backup-pending")
    if any(p.is_symlink() for p in (path, prior, tmp, backup)):
        raise Problem("Invalid checkpoint location.")
    if backup.exists():
        raise Problem(
            "An interrupted checkpoint backup needs review. Preserve the "
            ".backup-pending file privately before moving it out of the audio folder."
        )
    replacing = path.exists()
    if replacing:
        # Never rotate damaged active weights over the last usable checkpoint.
        read_state(path)
    keep_backup = False
    try:
        # Distinguish repeated runs even when they produced identical tensors.
        save_file(state, str(tmp), metadata={"revision": uuid.uuid4().hex})
        read_state(tmp)
        _history(path, prior, tmp, metrics, takes)
        if replacing:
            shutil.copyfile(path, backup)
        # A busy active file must leave the previous epoch intact.
        tmp.replace(path)
        if replacing:
            try:
                backup.replace(prior)
            except OSError:
                try:
                    backup.replace(path)
                except OSError as exc:
                    keep_backup = True
                    raise Problem(
                        "Checkpoint rollback failed. Preserve the .backup-pending "
                        "file privately and review the active and previous weights."
                    ) from exc
                raise
    finally:
        tmp.unlink(missing_ok=True)
        if not keep_backup:
            backup.unlink(missing_ok=True)


def train_speaker(studio, audio, order, job, tick):
    import accelerator
    import onnx

    device = accelerator.training_backend()
    import torch
    import torch.nn.functional as F
    from adapters import session, spectrum

    torch.set_num_threads(4)
    takes, signature = inspect(audio, order.dataset, tick)
    job.report = [t[1] for t in takes]
    job.report[-1] += "  ·  validation only"
    if order.action == "inspect":
        return
    job.report.insert(0, "Weight updates  ·  " + accelerator.training_device)
    path = audio / (order.profile + ".safetensors")
    offset = 0
    prior = None
    if order.resume:
        prior = read_state(path)
        if not np.array_equal(prior.get("dataset"), signature):
            raise Problem(
                "Resume requires the same recordings in the same order. Start a new run instead."
            )
        offset = int(prior["epoch"].item())
    tone = studio.load("tone")
    embeddings = []
    for frames, _ in takes:
        tick(5 + len(embeddings) * 10 // len(takes))
        embeddings.append(tone.embedding(spectrum(np.concatenate(frames))))
    target = np.mean(embeddings[:-1], axis=0, dtype=np.float32)
    if prior is not None:
        target = prior["speaker"]
    g, _ = graph(studio.root)
    base = {
        k: torch.from_numpy(onnx.numpy_helper.to_array(w).copy())
        for k, w in bindings(g).items()
    }
    names = ["/dec/resblocks.11/Add_1_output_0", "/dec/Add_7_output_0"]
    for name in names:
        g.graph.output.append(
            onnx.helper.make_tensor_value_info(
                name, onnx.TensorProto.FLOAT, [1, 32, None]
            )
        )
    features = session(g.SerializeToString(), allow_gpu=False)
    del g
    base = {k: v.to(device) for k, v in base.items()}
    params = {
        k: (
            torch.from_numpy(prior[k]).to(device) if prior else value.clone()
        ).requires_grad_()
        for k, value in base.items()
    }
    windows = [torch.hann_window(n, device=device) for n in (256, 1024)]

    def stfts(samples):
        return [
            torch.log1p(
                10
                * torch.stft(
                    samples.flatten(), len(win), window=win, return_complex=True
                ).abs()
            )
            for win in windows
        ]

    train = []
    validation = []
    count = sum(len(segments) for segments, _ in takes)
    for i, (segments, _) in enumerate(takes):
        for clip in segments:
            tick(15 + 35 * (len(train) + len(validation)) // count)
            spec = spectrum(clip)
            x, branches = features.run(
                names,
                {
                    "spec": spec.transpose(0, 2, 1),
                    "lengths": np.array([spec.shape[1]], np.int64),
                    "source": embeddings[i],
                    "target": target,
                    "tau": np.zeros(1, np.float32),
                },
            )
            item = (
                torch.from_numpy(x).to(device),
                torch.from_numpy(branches).to(device),
                stfts(torch.from_numpy(clip).to(device)),
            )
            (validation if i == len(takes) - 1 else train).append(item)
    del features

    def loss(example, diagnostics=None):
        x, branches, reference = example
        a = F.conv1d(
            F.leaky_relu(x, 0.1),
            params["first"],
            params["first_bias"],
            padding=25,
            dilation=5,
        )
        b = F.conv1d(
            F.leaky_relu(a, 0.1), params["second"], params["second_bias"], padding=5
        )
        signal = torch.tanh(
            F.conv1d(
                F.leaky_relu((branches + x + b) / 3, 0.01), params["weight"], padding=3
            )
        )
        if diagnostics is not None:
            diagnostics.add(signal.detach().cpu().numpy())
        return sum(
            (p - r).abs().mean() for p, r in zip(stfts(signal), reference, strict=True)
        ) / len(windows)

    def evaluate():
        with torch.no_grad():
            total = 0
            diagnostics = HeldOutAudio()
            for item in validation:
                tick(job.progress)
                total += loss(item, diagnostics).item()
            return total / len(validation), diagnostics

    initial, baseline = evaluate()
    job.report.append(f"Starting validation loss  ·  {initial:.5f}")
    job.report.append("Before training  ·  " + baseline.describe())
    clock = job._epoch_clock = EpochClock(offset, order.epochs)
    for epoch in range(order.epochs):
        clock.begin(offset + epoch + 1)
        total = 0
        for i, item in enumerate(train):
            tick(50 + 49 * (epoch * len(train) + i) // (order.epochs * len(train)))
            value = loss(item)
            total += value.item()
            value.backward()
            with torch.no_grad():
                for k, p in params.items():
                    p.sub_(order.rate * p.grad / p.grad.norm().clamp_min(0.001))
                    p.copy_(base[k] + (p - base[k]).clamp(-0.01, 0.01))
                    p.grad = None
        clock.phase("Checking validation audio")
        val, diagnostics = evaluate()
        diagnostics.require_usable()
        if not np.isfinite(total + val):
            raise Problem("Training diverged. Reduce the learning rate.")
        number = offset + epoch + 1
        state = {k: v.detach().cpu().numpy() for k, v in params.items()}
        state.update(
            epoch=np.array([number]),
            dataset=signature,
            speaker=target,
            validation=np.array([val]),
        )
        tick(job.progress)
        clock.phase("Saving checkpoint")
        metric = {
            "epoch": number,
            "loss": total / len(train),
            "validation": val,
            "peak": diagnostics.peak,
            "nearFullPercent": diagnostics.near_full_percent,
            "quietWindows": diagnostics.quiet,
            "windows": diagnostics.windows,
        }
        publish(path, state, [*job.metrics, metric], order.dataset)
        job.metrics.append(metric)
        clock.completed()
    job.report.append(diagnostics.describe())
    job.report.append(f"Validation change  ·  {val - initial:+.5f}  ·  lower is better")
