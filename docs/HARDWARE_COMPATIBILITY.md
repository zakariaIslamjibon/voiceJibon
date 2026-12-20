# Host and performance report

Tested 2026-12-20 on Windows 11 Pro x64 build 26300 with Ryzen 5 2600, 12 logical processors, approximately 24 GB RAM and a detected GTX 1650 with 4 GB VRAM. The original baseline used CPU. The [GPU evaluation](Acceleration.md) covers DirectML inference and CUDA training on this GTX 1650. ARM64, other GPUs, other Windows builds and smaller memory configurations remain untested. Allow space for approximately 1 GB of installed files, model packs, workspace audio, updates and temporary exports. Build tools and caches require additional space.

| Measurement | Observation |
|---|---|
| English warm synthesis | 40.28 seconds of audio in 2.86 seconds, real-time factor 0.071 on one run |
| Python suite with optional packs | 5 passed in 53.76 seconds on a repeat run, one test-client deprecation warning |
| Experimental training | Sequential epochs on synthetic audio. Validation loss 0.247732 then 0.247534 after resume |
| Installed runtime | Authenticated restart, English and Bengali rendering, English recognition, one epoch and post-training synthesis. Separate validation loss 0.275473 |
| Local package verification | ZIP CRC passed for 7,902 entries. All installed files matched the 7,902 portable source file digests |
| Post-preview regression | 8 Python tests in 57.89 seconds with packs and 16 .NET tests including live release lookup. The three-way comparison of installed files, ZIP and portable files passed |
| Mixed CLI example | 4.71 seconds of mono PCM at 22,050 Hz, 207,884-byte WAV. A repeated command preserved the original file |

These observations are workload-specific. Disk cache, processor load and input length matter. No percentile latency, peak RAM, perceptual quality, intelligibility, speaker identity, sustained load or cross-device GPU performance baseline is established. Spectral reconstruction loss does not measure speaker similarity.

Repeat the inference tests using [development instructions](Development.md) with the exact model revisions and eligible test data. For qualification record cold and warm times separately, peak working set, disk use, model load time, output duration and a human review of pronunciation and timing.
