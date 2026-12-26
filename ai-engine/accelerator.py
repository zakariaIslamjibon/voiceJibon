"""Load private optional runtimes before importing native model libraries."""

import os
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
DEPS = ROOT if (ROOT / "python312._pth").exists() else ROOT.parent / ".local"
ENABLED = os.environ.get("VJ_ACCELERATION") == "gpu"
DML = DEPS / "dml"
CUDA = DEPS / "cuda"
CUDA_BINS = tuple(
    CUDA / "nvidia" / part
    for part in ("cu13/bin/x86_64", "cudnn/bin", "cusparselt/bin")
)
CUDA_INSTALLED = (CUDA / "torch").is_dir() and all(p.is_dir() for p in CUDA_BINS)
_dll_handles = []
if ENABLED and (DML / "onnxruntime").is_dir():
    sys.path.insert(0, str(DML))

import onnxruntime as ort

requested = ENABLED and "DmlExecutionProvider" in ort.get_available_providers()
fallback = False
last_device = "CPU"
training_device = "Not run"
cuda_blocked = False


def training_backend():
    """Select CUDA only with a working allocation on an eligible device."""
    global training_device
    if ENABLED and CUDA_INSTALLED and "torch" not in sys.modules:
        # The Windows CUDA wheels live beside the isolated runtime. Keep the
        # loader handles alive and limit the PATH change to this child process.
        if sys.platform == "win32" and not _dll_handles:
            _dll_handles.extend(os.add_dll_directory(str(p)) for p in CUDA_BINS)
            os.environ["PATH"] = os.pathsep.join(
                [*map(str, CUDA_BINS), os.environ.get("PATH", "")]
            )
        sys.path.insert(0, str(CUDA))
    import torch

    training_device = "CPU"
    if ENABLED and not cuda_blocked and torch.cuda.is_available():
        try:
            free, _ = torch.cuda.mem_get_info()
            if free >= 1024**3:
                torch.zeros(1, device="cuda").cpu()
                training_device = "CUDA"
                return "cuda"
        except (RuntimeError, OSError):
            pass
    return "cpu"


def train_with_recovery(train, studio, source, order, job, tick):
    """Retry incomplete epochs on CPU after a CUDA allocation failure."""
    global cuda_blocked
    import gc

    training_backend()
    import torch

    try:
        train(studio, source, order, job, tick)
        return
    except torch.cuda.OutOfMemoryError:
        if training_device != "CUDA":
            raise
        cuda_blocked = True
    job._epoch_clock = None
    gc.collect()
    torch.cuda.empty_cache()
    completed = len(job.metrics)
    retry = order.model_copy(
        update={
            "epochs": order.epochs - completed,
            "resume": bool(completed) or order.resume,
        }
    )
    train(studio, source, retry, job, tick)
    job.report.append("CUDA ran out of memory. Remaining epochs ran on CPU.")


def status():
    return {
        "requested": ENABLED,
        "directml": requested and not fallback,
        "fallback": fallback,
        "last": last_device,
        "training": training_device,
        "cudaInstalled": CUDA_INSTALLED,
    }


def native(path, gpu):
    opts = ort.SessionOptions()
    opts.intra_op_num_threads = 4
    opts.add_session_config_entry("session.intra_op.allow_spinning", "0")
    opts.log_severity_level = 3
    providers = ["CPUExecutionProvider"]
    if gpu:
        opts.enable_mem_pattern = False
        opts.execution_mode = ort.ExecutionMode.ORT_SEQUENTIAL
        providers.insert(0, "DmlExecutionProvider")
    result = ort.InferenceSession(path, opts, providers=providers)
    if gpu:
        result.disable_fallback()
        if "DmlExecutionProvider" not in result.get_providers():
            raise RuntimeError("DirectML is unavailable.")
    return result


class Session:
    """Retry a failed DirectML operation once using the CPU implementation."""

    def __init__(self, path, *, allow_gpu=True):
        global fallback
        self.path = path if isinstance(path, bytes) else str(path)
        self.gpu = allow_gpu and requested and not fallback
        if self.gpu:
            try:
                self.model = native(self.path, True)
                return
            except Exception:  # noqa: BLE001 - native bindings expose multiple exception classes
                self.gpu = False
                fallback = True
        self.model = native(self.path, False)

    def get_inputs(self):
        return self.model.get_inputs()

    def run(self, *args):
        global fallback, last_device
        if self.gpu:
            try:
                result = self.model.run(*args)
                last_device = "DirectML + CPU"
                return result
            except Exception:  # noqa: BLE001 - retry CPU and propagate any second failure
                self.model = native(self.path, False)
                self.gpu = False
                fallback = True
        last_device = "CPU"
        return self.model.run(*args)
