# Known limitations

See [current limitations](docs/KNOWN_LIMITATIONS.md) for private storage, hardware validation and the unresolved Pillow advisory.

* Tiny Swara is CPU-only. It accepts Bengali script with its own independent phoneme mapping. Mixed offers Tiny Swara F with Piper for ordinary speech. The separate Auto option still uses Piper and noncommercial MMS. Both new voices require listener tests. Book and dubbing selection need separate interactive qualification.

* Only one Windows 11 computer is qualified for this preview. High contrast, Narrator, other DPIs, a physical microphone and clean-machine deployment require testing.
* The single-voice engines switch across scripts. English prosody, Bengali pronunciations, voice likeness and recognition accuracy need independent listening and benchmark data. MMS use is noncommercial. Choose Bengali with Zipformer for Bengali captions. Auto and translation still use Whisper. Whisper Tiny returned Latin characters on three synthetic Bengali clips. See [speech evaluation](docs/SPEECH_EVALUATION.md).
* Multi-take training uses up to 12 authorized recordings and updates 22,816 decoder parameters. The full speaker encoder remains frozen. Similarity, noisy data and real-world professional voice quality require separate evaluation.
* Clips are mono. Timeline and book workflows are limited. Dubbing can drift and only produces audio. Streaming synthesis is unavailable. GPU acceleration has been tested on one GTX 1650 only. Variable-length speaker embeddings and frozen training features use CPU after a DirectML crash during resume. A native driver failure can terminate a job. Select CPU and resume from the last saved checkpoint.
* Music generation, prompt sound effects, visual media generation, avatars, full performance control, visual automation, AI Producer, conversational agents and shared workspaces are missing. See docs/FEATURE_GAP_ANALYSIS.md.
* Release checks display metadata only. The per-user 0.1.0 to 0.2.0 upgrade passed on one host. Binary redistribution, signatures, repair, rollback and independent deployment remain unqualified. Local workspace data is unencrypted.
* FastAPI's test client reports an HTTP client deprecation warning. The default PyPI lookup skips the local CPU Torch build. Run scripts/Check-Torch.ps1 for the additional exact OSV and upstream PyPI checks. See [audit scope](docs/Audit.md).
