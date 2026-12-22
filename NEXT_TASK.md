# Resume here

The owner approved V4. Phase 4A is at the [V5 decision](docs/NEXT_STEPS.md). Read [Windows validation](docs/WINDOWS_VALIDATION.md) and [recovery](SESSION_RESUME.md). Reuse the local 26-page V5 PDF and original captures. Await feedback before starting work. Do not start a runner, migrate more workspaces, train, release or merge. Guidance below applies after authorization.

Use [TASKS.json](TASKS.json) for priority overrides and dependencies. The first eligible entry takes precedence over ledger order. Use Development-Status.ps1 to locate any interrupted or unintegrated batch on this machine. If a worker is active, avoid editing its files or starting another worker. Inspect changed files, compare the recorded base with main, run focused tests, and reconcile the evidence before integrating. Do not discard incomplete work.

For speech changes trace ai-engine/adapters.py through the job path. Check both Bengali and ASCII input, duration and script preservation. Test actual model execution separately from text fixtures. Never interpret a machine transcript as a listener evaluation. Revisit [blockers](BLOCKERS.md) when inputs change. Follow [the runner guide](docs/DevelopmentRunner.md) and [roadmap](docs/IMPLEMENTATION_ROADMAP.md).
