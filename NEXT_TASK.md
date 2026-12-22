# Resume here

The owner authorized Direction D for the five-workspace pilot only. The pilot is ready for [owner review](docs/NEXT_STEPS.md). Read [the evidence](docs/VALIDATION_REPORT.md) and reuse the 81-page local V4 PDF at output/pdf/voiceJibon-native-ui-review-v4.pdf. Await explicit feedback. Do not start a runner, expand functionality, train models or merge. The guidance below applies after authorization.

Use [TASKS.json](TASKS.json) for priority overrides and dependencies. The first eligible entry takes precedence over ledger order. Use Development-Status.ps1 to locate any interrupted or unintegrated batch on this machine. If a worker is active, avoid editing its files or starting another worker. Inspect changed files, compare the recorded base with main, run focused tests, and reconcile the evidence before integrating. Do not discard incomplete work.

For speech changes trace ai-engine/adapters.py through the job path. Check both Bengali and ASCII input, duration and script preservation. Test actual model execution separately from text fixtures. Never interpret a machine transcript as a listener evaluation. Revisit [blockers](BLOCKERS.md) when inputs change. Follow [the runner guide](docs/DevelopmentRunner.md) and [roadmap](docs/IMPLEMENTATION_ROADMAP.md).
