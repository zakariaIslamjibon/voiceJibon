# Resume here

Use [the active inventory](docs/VOICE_MUSIC.md) and [queue](TASKS.json). Keep Signature frozen. Next eligible task is bn-grouped-number-context (VJ-08.26). Inspect ai-engine/narration.py, bangla_text.py and the existing grouped amount and code tests. Compare Bengali and English labels with Bengali units, phone numbers and unlabelled identifiers. Check source offsets and real speech in each original Bengali voice. Keep recognition and listener conclusions separate. Reuse [speech evaluation](docs/SPEECH_EVALUATION.md) and [turn recovery checks](docs/WINDOWS_VALIDATION.md).

Reuse [Voice Library and title verification](docs/WINDOWS_VALIDATION.md) and [name and count evidence](docs/SPEECH_EVALUATION.md). The school phrase lost a word ending in recognition. Compare new contexts before considering a pronunciation change. Avoid broad replacements for Fahrenheit or morning words.

Keep model runs and isolated tests separate. Use only isolated preview libraries and authorized synthetic fixtures. Never migrate the regular library for testing. Preserve the existing bookmark, speed, deletion, comparison, export, interrupted commit and [training](docs/Training.md) evidence unless related changes require a new test.

Use [TASKS.json](TASKS.json) for priority overrides and dependencies. The first eligible entry takes precedence over ledger order. Use Development-Status.ps1 to locate any interrupted or unintegrated batch on this machine. If a worker is active, avoid editing its files or starting another worker. Inspect changed files, compare the recorded base with main, run focused tests, and reconcile the evidence before integrating. Do not discard incomplete work.

For speech changes trace ai-engine/adapters.py through the job path. Check both Bengali and ASCII input, duration and script preservation. Test actual model execution separately from text fixtures. Never interpret a machine transcript as a listener evaluation. Revisit [blockers](BLOCKERS.md) when inputs change. Follow [the runner guide](docs/DevelopmentRunner.md) and [roadmap](docs/IMPLEMENTATION_ROADMAP.md).
