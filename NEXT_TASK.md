# Resume here

Use [the active inventory](docs/VOICE_MUSIC.md) and [queue](TASKS.json). Keep Signature frozen. Begin with voice-library-handoff (VJ-08.13). Exercise the real Voice Library actions for Bengali, mixed speech and an unavailable pack. Verify language, voice, pitch availability, original script, selected export and project restoration. Do not silently replace an incompatible voice or an existing recording.

Reuse the [native temperature and batch results](docs/WINDOWS_VALIDATION.md). The [speech baseline](docs/SPEECH_EVALUATION.md) records a Fahrenheit split and a first-word discrepancy. Use fresh contexts or a listener decision before adopting phonetic changes. Avoid repeating the prior comparison or tuning the recognizer to force a pass.

Keep model runs and isolated tests separate. Use only isolated preview libraries and authorized synthetic fixtures. Never migrate the regular library for testing. Preserve the existing bookmark, speed, deletion, comparison, export, interrupted commit and [training](docs/Training.md) evidence unless related changes require a new test.

Use [TASKS.json](TASKS.json) for priority overrides and dependencies. The first eligible entry takes precedence over ledger order. Use Development-Status.ps1 to locate any interrupted or unintegrated batch on this machine. If a worker is active, avoid editing its files or starting another worker. Inspect changed files, compare the recorded base with main, run focused tests, and reconcile the evidence before integrating. Do not discard incomplete work.

For speech changes trace ai-engine/adapters.py through the job path. Check both Bengali and ASCII input, duration and script preservation. Test actual model execution separately from text fixtures. Never interpret a machine transcript as a listener evaluation. Revisit [blockers](BLOCKERS.md) when inputs change. Follow [the runner guide](docs/DevelopmentRunner.md) and [roadmap](docs/IMPLEMENTATION_ROADMAP.md).
