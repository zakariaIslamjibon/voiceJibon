# Signature delivery sequence

1. Preserve the Windows baseline and earlier studies on a feature branch. Completed.
2. Implement the shared WinUI shell, themed resources, five destinations and existing-service connections. Completed for the pilot scope.
3. Exercise the isolated preview, correct modal and state defects, rerun checks and assemble the report. Completed subject to [environment limits](VALIDATION_REPORT.md).
4. Stop at [owner review](NEXT_STEPS.md). Further UI migration and functional development require separate approval.

The shared window retains its existing injected database and engine. SignatureSession holds navigation and selected take state. DraftOptions stores editor settings in the current preferences table. Presentation stays in the shell and workspace partial classes. The legacy branch remains the rollback reference. No schema migration is required.
