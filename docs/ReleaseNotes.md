# voiceJibon 0.2.1-preview.1

Windows x64 source preview by Zakaria Islam Jibon. Includes the English WinUI application, Python engine, development tools and tests. CPU processing remains the default.

- Download Tiny Swara (9 MB) for two Bengali CPU narrators with adjustable speed. Includes Bengali number and abbreviation expansion. Review model and data terms. Auto continues to use MMS.
- Use the PowerShell development scripts for bounded checks, isolated tasks and explicit thread resumption. The bundled CLI encountered a Windows sandbox package identity error on the test host. See docs/DevelopmentRunner.md.
- Select Bengali with translation disabled to use a dedicated local Zipformer pack. On three synthetic sentences, the recognizer returned Bengali script with 2 then 3 edits against 34 reference words. Auto and translation still rely on Whisper and may miss Bengali speech.
- Train 22,816 OpenVoice decoder parameters on multiple consented takes with separate validation, resume, backup and cancellation. The base model is required. Human speaker likeness is unverified.
- Enable optional DirectML speech processing and NVIDIA CUDA weight updates in Settings. Tested on a GTX 1650. Speaker embeddings and transcription stay on CPU.
- Added an isolated Python client, command line and optional hardware regression checks.

See docs/Development.md, docs/Manual.md, docs/Training.md, docs/Acceleration.md and THIRD_PARTY_NOTICES.md. Models and acceleration runtimes are separate downloads. MMS Bengali synthesis is for noncommercial use only. The local Windows builds are unsigned. No binaries, model weights, personal recordings or trained voices are distributed with this release. The attached inventory describes a local Windows build including development dependencies. Optional CUDA package pins are separate in scripts/Cuda.txt.
