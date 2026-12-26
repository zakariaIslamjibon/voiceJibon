# Status · 27 December 2026

The [active ledger](docs/VOICE_MUSIC.md) covers Voice and Music on Windows. The [Signature foundation](docs/design/SIGNATURE_WINDOWS.md) is frozen. Local tests cover unnamed scripts, saved comparisons, selected exports, history recovery and permission withdrawal. See [Windows evidence](docs/WINDOWS_VALIDATION.md) and [speech measurements](docs/SPEECH_EVALUATION.md). Listener quality, physical accessibility, licensed regional training data and offline music generation remain open.

See [native product status](docs/PROJECT_STATUS.md) for continued development following V9 approval and [Windows validation](docs/WINDOWS_VALIDATION.md) for scope. Earlier entries are historical.

The [native design review](docs/design/DESIGN_QA_REPORT.md) covers current local checks. [Planning views](docs/design/SCREEN_INVENTORY.md) keep session notes only. They do not add generation, training, collaboration or execution engines. See [the current scope](docs/PROJECT_STATE.md) before following historical next actions below.

After the 0.2.1 preview, My voices restores the report and selected takes for either of the two saved checkpoint files. Legacy backups without a report need manual review. See [recovery](docs/Training.md).

Studio now measures sustained quiet passages and provides playhead navigation to two signal findings. See the isolated [desktop inspection](docs/UX_AUDIT.md).

The current development branch includes incremental long narration, source progress, cancellation checks and multi-take held-out audio diagnostics after the 0.2.1 preview. See [speech evaluation](docs/SPEECH_EVALUATION.md) and [training](docs/Training.md).

Development controls and evidence after the source release are tracked in [PROGRESS.md](PROGRESS.md). The 0.2.0 per-user upgrade passed on the original host. Release and package verification are separate from feature acceptance.

Source preview 0.2.1-preview.1 targets Windows x64. [Official repository](https://github.com/zakariaIslamjibon/voiceJibon) and [release history](https://github.com/zakariaIslamjibon/voiceJibon/releases) are the public records. The distribution scope is source and review evidence only.

- [Preview source 6fad125](https://github.com/zakariaIslamjibon/voiceJibon/commit/6fad125e68f89929ef59060cfe1e1d1d50065533) passed [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/50605424305). [The release](https://github.com/zakariaIslamjibon/voiceJibon/releases/tag/v0.1.0-preview.1) has a verified source archive, dependency inventory, manifest and checksums. All four asset digests matched. The release has no publisher signature.
- The local Release build completed with zero warnings and errors. After the preview, 16 .NET tests passed including the opt-in live channel lookup. The expanded suite passed all 10 Python tests with packs and the optional round trip enabled in 80.06 seconds. The measurements revealed [Bengali transcript failures](docs/SPEECH_EVALUATION.md) despite successful audio transport. One test-client deprecation warning remains. Ruff passed.
- Added a source-only Python client and CLI. An English and Bengali noncommercial test script produced 103,920 samples at 22,050 Hz. The CLI refused to overwrite that WAV. Neither tool is part of the original release tag.
- Real audio checks covered English, Bengali, mixed input, reference conversion, recognition, checkpoint training and resume. [Hardware results](docs/HARDWARE_COMPATIBILITY.md) and [screens](docs/UX_AUDIT.md) record the tested scope.
- Built unsigned ZIP and per-user MSI. Installation returned success. Both shortcuts exist. All 7,902 installed files matched portable copies by SHA-256. The installed engine passed restart and real inference checks. This is a same-host installation.
- [Coverage](docs/FEATURE_GAP_ANALYSIS.md) records 7 narrow verified tasks out of 489. No aggregate product parity claim.

## Bengali caption milestone

Explicit Bengali transcription now uses a separate hash-pinned Zipformer pack. Two synthetic trials produced Bengali script on all three sentences with 2 then 3 edits against 34 words. Longer authenticated transcription and unload passed. 10 existing Python tests plus 2 Bengali tests passed, as did 15 offline .NET tests. The opt-in release lookup was rate-limited by GitHub. The first preview is unchanged.

## Multi-take training milestone

My voices supports 3–12 consented recordings, validation by recording, profile-specific parameter updates and a previous checkpoint. The synthetic reference test saved and resumed two epochs and generated a new utterance. See [training](docs/Training.md). The base converter remains necessary. Human similarity testing is pending.

## Acceleration milestone

Opt-in DirectML inference, a CPU recovery path and optional NVIDIA CUDA weight updates were exercised on a GTX 1650. The training test used 115,748,352 peak allocated PyTorch bytes. A native DirectML failure on a second variable-length embedding led to keeping speaker embeddings and frozen training features on CPU. See [measurements](docs/Acceleration.md). Standard CI runs without hardware-dependent tests. CPU evaluation passed 16 tests with one GPU test skipped. The separate DirectML and CUDA run passed all five training and provider tests. The portable package passed multilingual speech, recognition, multi-take training and trained synthesis in an isolated workspace. All 7,950 ZIP entries passed CRC checks.

## Next actions

1. Qualify Bengali recognition on authorized real recordings. The [developer client milestone](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/50606176197) passed Windows CI. Reproduce the full package in a clean Windows environment.
2. Exercise keyboard, Narrator, scaled displays, microphone and interrupted downloads.
3. Extend authorized training and bilingual evaluation, isolate timelines and improve dubbing timing.
4. Review all binary dependencies, source obligations and publisher signing. Test upgrades and data recovery before enabling update installation.
5. Continue the remaining [roadmap](docs/IMPLEMENTATION_ROADMAP.md) and update the ledger after each test.
