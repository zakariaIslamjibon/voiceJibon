<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/branding/dark.svg">
  <img width="275" alt="voiceJibon" src="assets/branding/light.svg">
</picture>

**Your Voice. Your Freedom.**

A local-first Windows studio by **Zakaria Islam Jibon**. Turn scripts into narration, work with authorized voices, transcribe recordings and mix clips without an account or speech API. The app uses native WinUI 3 controls, an English interface and a local inference service with optional GPU support.

**0.2.1 preview** · [Manual](docs/Manual.md) · [Build from source](docs/Development.md) · [Voice and Music coverage](docs/VOICE_MUSIC.md) · [Security](SECURITY.md)

![The speech editor and locally generated waveform](docs/screenshots/speech-dark.jpg)

## Getting started

This public preview is source-first. Build on Windows x64 using [the developer guide](docs/Development.md). Run voiceJibon.exe from a complete publish folder or install the locally built per-user MSI. Never extract a single executable from the package. Open **AI models** and download a voice. All six packs are optional. The model manager verifies each file before use.

| Task | Local engine | Download | Limits |
|---|---|---:|---|
| English narration | Piper LJ Speech | 64 MB | One US voice |
| Bengali narration | Tiny Swara INT8 | 9 MB | Two CPU voices with adjustable speed. See model and data terms |
| Bengali narration | Meta MMS ONNX | 115 MB | CC BY-NC 4.0, noncommercial only |
| Voice cloning and conversion | OpenVoice V2 ONNX | 132 MB | Reference tone transfer requires permission |
| Bengali captions | Bangla Zipformer INT8 | 74 MB | Select Bengali explicitly. CC BY-SA 4.0, review data terms |
| Other captions and translation | Whisper Tiny Q5 | 33 MB | Review transcription errors. Translation targets English |

**Bengali captions on main.** Install Bangla Zipformer, open Speech to Text, choose Bengali and leave translation off. Auto and translation still use Whisper Tiny and can miss Bengali speech. Review the [measurements](docs/SPEECH_EVALUATION.md) before dubbing or export. The first preview predates this fix.

Select **Mixed** with Tiny Swara and Piper for Bengali and English passages. Rendering, import and recognition stay local. Downloading packs contacts Hugging Face. A manual release check contacts GitHub. There is no mandatory telemetry. See [model terms](THIRD_PARTY_NOTICES.md) before using a model or sharing output.

## What works today

See [development controls](docs/DevelopmentRunner.md) for bounded local Codex batches. The development branch also includes a [Python client and CLI](docs/Python.md) for local WAV generation. This developer tool was added after the [first source preview](https://github.com/zakariaIslamjibon/voiceJibon/releases/tag/v0.1.0-preview.1).

* Generate a script, selected passage or paragraph batch. Compare two readings, reopen the selected take and export WAV, MP3, OGG, FLAC, AIFF or Apple Lossless in M4A.
* Import and record references with consent. [Multi-take voice training](docs/Training.md) adapts 22,816 decoder parameters and saves a speaker embedding, with a separate validation take and checkpoint recovery. Single-reference mode still supports 224 weights. Professional output quality is unverified.
* Edit mono clips, mix tracks, assemble chapters, correct subtitles and try audio dubbing. These workflows have different levels of testing. [Known limitations](KNOWN_ISSUES.md) list the gaps.

![Timeline with a local narration track](docs/screenshots/timeline-light.jpg)

## Compatibility and support

Tested on Windows 11 Pro x64, Ryzen 5 2600, 24 GB RAM and a GTX 1650. CPU is the default. [Optional acceleration](docs/Acceleration.md) uses DirectML for supported speech operations and CUDA for fine-tuning on compatible NVIDIA systems. Allow about 1 GB for the app plus models and working audio. Other hardware is unqualified. If the engine stops, use **AI models → Refresh**. If the app fails at launch, verify that voiceJibon.pri and all three XBF files are next to the executable.

The [roadmap](docs/IMPLEMENTATION_ROADMAP.md) focuses on Voice and Music. Music import and mixing work locally. Offline music generation and authentic regional models still require qualification. The current preview has no hosted service dependency or proprietary model integration. This independent project is not affiliated with ElevenLabs.

See the [audit](docs/ELEVENLABS_FEATURE_AUDIT.md), [architecture](docs/Architecture.md), [API](docs/API.md), [hardware results](docs/HARDWARE_COMPATIBILITY.md) and [design system](docs/DESIGN_SYSTEM.md).

## Verification and contribution

For a locally produced build compare SHA256SUMS.txt with `Get-FileHash -Algorithm SHA256` for each file. A checksum only verifies content against a trusted digest. No official Windows signing certificate is configured. See [release policy](docs/Audit.md) and [contributing](CONTRIBUTING.md).

Copyright © 2026 Zakaria Islam Jibon. Original code is licensed under [AGPL-3.0-only](LICENSE). Dependencies and model weights have [separate terms](THIRD_PARTY_NOTICES.md). See the [brand policy](TRADEMARK.md).
