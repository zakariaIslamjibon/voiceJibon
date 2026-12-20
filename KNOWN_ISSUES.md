# Known limitations

* Only one Windows 11 computer is qualified for this preview. High contrast, Narrator, other DPIs, a physical microphone and clean-machine deployment require testing.
* The single-voice engines switch across scripts. English prosody, Bengali pronunciations, voice likeness and recognition accuracy need independent listening and benchmark data. MMS use is noncommercial. Choose Bengali with Zipformer for Bengali captions. Auto and translation still use Whisper. Whisper Tiny returned Latin characters on three synthetic Bengali clips. See [speech evaluation](docs/SPEECH_EVALUATION.md).
* Multi-take training uses up to 12 authorized recordings and updates 22,816 decoder parameters. The full speaker encoder remains frozen. Similarity, noisy data and real-world professional voice quality require separate evaluation.
* Clips are mono. Timeline and book workflows are limited. Dubbing can drift and only produces audio. Streaming synthesis is unavailable. GPU acceleration has been tested on one GTX 1650 only. Variable-length speaker embeddings and frozen training features use CPU after a DirectML crash during resume. A native driver failure can terminate a job. Select CPU and resume from the last saved checkpoint.
* Music generation, prompt sound effects, visual media generation, avatars, full performance control, visual automation, AI Producer, conversational agents and shared workspaces are missing. See docs/FEATURE_GAP_ANALYSIS.md.
* Release checks display metadata only. Binary redistribution, signatures, repair, rollback and upgrades remain unqualified. Local workspace data is unencrypted.
* FastAPI's test client reports an HTTP client deprecation warning. The CPU Torch build needs separate vulnerability monitoring.
