# Resume here

The owner declined the native baseline and directions A, B and C. [Direction D · Signature](docs/design/SIGNATURE_REVIEW.md) awaits explicit owner approval. Only requested concept revisions are eligible. Do not launch the development runner or edit application code while this gate is open. Follow [the handoff](docs/NEXT_TASK.md) after approval. The previous bn-caption-export task remains deferred until final design acceptance.

Use [TASKS.json](TASKS.json) for priority overrides and dependencies. The first eligible entry takes precedence over ledger order. Use Development-Status.ps1 to locate any interrupted or unintegrated batch on this machine. If a worker is active, avoid editing its files or starting another worker. Inspect changed files, compare the recorded base with main, run focused tests, and reconcile the evidence before integrating. Do not discard incomplete work.

For speech changes trace ai-engine/adapters.py through the job path. Check both Bengali and ASCII input, duration and script preservation. Test actual model execution separately from text fixtures. Never interpret a machine transcript as a listener evaluation. Revisit [blockers](BLOCKERS.md) when inputs change. Follow [the runner guide](docs/DevelopmentRunner.md) and [roadmap](docs/IMPLEMENTATION_ROADMAP.md).
