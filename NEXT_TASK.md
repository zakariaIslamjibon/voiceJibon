# Resume here

Phase 4B refinements are at [V7 owner review](docs/NEXT_STEPS.md). Read [recovery](SESSION_RESUME.md), [evidence](docs/WINDOWS_VALIDATION.md) and the five [Phase 4C design proposals](docs/PHASE_4C_DESIGN.md). Retain the local V7 PDF, original native captures, measurements, sample WAVs and earlier reviews. Wait for explicit owner feedback. No runner, Phase 4C implementation, training, new backend, release or main merge is authorized. The guidance below applies after authorization.

Use [TASKS.json](TASKS.json) for priority overrides and dependencies. The first eligible entry takes precedence over ledger order. Use Development-Status.ps1 to locate any interrupted or unintegrated batch on this machine. If a worker is active, avoid editing its files or starting another worker. Inspect changed files, compare the recorded base with main, run focused tests, and reconcile the evidence before integrating. Do not discard incomplete work.

For speech changes trace ai-engine/adapters.py through the job path. Check both Bengali and ASCII input, duration and script preservation. Test actual model execution separately from text fixtures. Never interpret a machine transcript as a listener evaluation. Revisit [blockers](BLOCKERS.md) when inputs change. Follow [the runner guide](docs/DevelopmentRunner.md) and [roadmap](docs/IMPLEMENTATION_ROADMAP.md).
