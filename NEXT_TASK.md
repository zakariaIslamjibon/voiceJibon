# Resume here

Use [the active inventory](docs/VOICE_MUSIC.md) and [queue](TASKS.json). Keep Signature frozen. Start with bn-unit-pronunciation (VJ-08.25). Investigate Fahrenheit first. Compare Bengali Fahrenheit readings with equivalent numeric spellings in both Tiny Swara voices. Preserve the Celsius fix. Use additional held-out sentences, including a following word after the unit. Log the full recognized unit separately from numeric accuracy, with durations, clipping and unchanged offsets. Never tune the recognizer to force a pass. If a listening decision is needed, move to the next eligible incomplete core Voice workflow.

Reuse the [30-line native recovery evidence](docs/WINDOWS_VALIDATION.md) and [Bengali signal and recognition baseline](docs/SPEECH_EVALUATION.md). Fahrenheit and the first-word discrepancy in the signal comparison remain open. Avoid repeating the batch unless recovery changes.

Keep model runs and isolated tests separate. Use only isolated preview libraries and authorized synthetic fixtures. Never migrate the regular library for testing. Preserve the existing bookmark, speed, deletion, comparison, export, interrupted commit and [training](docs/Training.md) evidence unless related changes require a new test.

Use [TASKS.json](TASKS.json) for priority overrides and dependencies. The first eligible entry takes precedence over ledger order. Use Development-Status.ps1 to locate any interrupted or unintegrated batch on this machine. If a worker is active, avoid editing its files or starting another worker. Inspect changed files, compare the recorded base with main, run focused tests, and reconcile the evidence before integrating. Do not discard incomplete work.

For speech changes trace ai-engine/adapters.py through the job path. Check both Bengali and ASCII input, duration and script preservation. Test actual model execution separately from text fixtures. Never interpret a machine transcript as a listener evaluation. Revisit [blockers](BLOCKERS.md) when inputs change. Follow [the runner guide](docs/DevelopmentRunner.md) and [roadmap](docs/IMPLEMENTATION_ROADMAP.md).
