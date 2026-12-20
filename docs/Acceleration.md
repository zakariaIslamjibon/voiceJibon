# Windows GPU acceleration

CPU is the default. On the Settings page select **Prefer GPU with CPU fallback** and **Apply and refresh**. Changing providers restarts the local worker and clears cached models. Finish any active job first. Return to Settings after a job to see the last ONNX session and training device. A detected graphics card alone does not guarantee GPU work.

## Runtime setup

From a trusted Windows x64 checkout, follow Development.md to create the Python 3.12 environment and run one of these commands. All downloads are optional. The CUDA packages require several GB of disk space and a compatible NVIDIA driver.

```powershell
./scripts/Acceleration.ps1
./scripts/Acceleration.ps1 -Cuda
```

The first installs an isolated DirectML runtime in .local/dml. The second prepares both that runtime and the CUDA PyTorch stack under .local/cuda. Build the package after setting up DirectML to include that provider locally. The MSI and ZIP omit the optional CUDA stack. For an installed 0.2.0 build, close the app and run `./scripts/Acceleration.ps1 -Installed -Cuda` from a prepared source checkout. This adds a separate engine/cuda directory outside MSI management. The GPU libraries are loaded by the child only. No permanent system PATH change is needed.

| Task | Provider when enabled |
|---|---|
| Piper narration, MMS synthesis and OpenVoice conversion | DirectML and CPU according to ONNX operator placement |
| Speaker embedding and frozen training features | CPU |
| Decoder gradients, spectral loss and updates | PyTorch CUDA with available memory, otherwise CPU |
| Whisper, Bangla Zipformer and media editing | CPU |

The worker retries failed DirectML sessions on CPU for recoverable API exceptions. It checks for at least 1 GiB free CUDA memory before selecting CUDA. On a CUDA allocation failure the training loop can retry unfinished epochs on CPU from the last completed snapshot. A native crash requires an engine restart. Select CPU before retrying if the driver is unstable. No forced GPU memory exhaustion or driver crash recovery test was performed.

## Reference checks on 2026-12-20

Windows 11 x64, GTX 1650 4 GB, NVIDIA driver 621.47. DirectML 1.24.4 refers to the ONNX Runtime package version. The optional training runtime used PyTorch 2.16.0+cu132. The test counted ONNX profile events on actual inputs. Two English renders showed 3,856 DirectML and 1,360 CPU events, two OpenVoice conversions showed 1,786 DirectML and 4 CPU events. In a separate run two Bengali renders showed 3,816 DirectML and 1,324 CPU events. Counts are not speedup factors. The second English render took 0.203 seconds for 76,288 samples at 22,050 Hz. The first call included initialization. Different machines and clips may be slower on GPU.

The first resumed run exposed a native DirectML failure in variable-length speaker embedding. That encoder and the frozen feature graph now run on CPU. After this change, the multi-take test measured 115,748,352 peak allocated CUDA bytes in PyTorch, excluding driver and DirectML memory. Validation loss changed from 0.30977 to 0.30867 and then 0.30861 after resume. The test also checked cancellation, backup integrity, changed weights and rendering from the trained checkpoint. It used synthetic speech and did not establish perceptual quality.

Run the opt-in checks with all five packs installed. Only set the bilingual flag for authorized noncommercial evaluation.

```powershell
$env:VJ_MODELS = Join-Path $env:LOCALAPPDATA 'voiceJibon/models'
$env:VJ_ACCELERATION = 'gpu'
$env:VJ_GPU_TESTS = '1'
$env:VJ_CUDA_TESTS = '1'
$env:VJ_ROUNDTRIP = '1'
.venv/Scripts/python -m pytest ai-engine -qs
```

For CPU regression runs use a fresh shell and omit the GPU variables. No AMD or Intel qualification was performed.
