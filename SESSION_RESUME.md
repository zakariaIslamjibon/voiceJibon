# Windows pilot recovery

Branch codex/signature-native-pilot. Last synchronized baseline before this documentation update was 6f081e3. Use git log -1 --oneline for the current recovery commit. V3 application reference is a4fe7b0. The baseline has five native destinations with local speech generation and export. The 489 workflow ledger entries and all 90 Signature views are preserved.

## Phase 3.5 · native refinement

The owner authorized Phase 3.5 on this branch. V3 remains in output/pdf. The four unfinished source changes at d0cc636 were reapplied without overwriting V3 documentation. Last commit at this checkpoint is 8439ebb. Use git log -1 --oneline to identify the current tip.

Native runs 5 and 6 finished. Compact player spacing, action visibility, dialog layout, safe names and cancellation checks are corrected. Release build clean, 62 desktop tests passed and one skipped. Isolated Python 24 passed and 7 development checks passed. Real picker, cold restart and matching WAV samples checked.

Next action: Preserve the isolated native captures, compare V3 to V4, update the ledger, audit changes and synchronize only this feature branch.

## Checks

Use dotnet build VoiceJibon.sln -c Release --no-restore and dotnet test tests/VoiceJibon.Tests -c Release --no-build. See docs/VALIDATION_REPORT.md for isolated Python checks and fresh-profile capture instructions. Keep all model results distinct from isolated tests.

Keep the V3 evidence, all 90 design views and 489 workflows. No further migration, training, release or merge before approval. See docs/VALIDATION_REPORT.md for environment limits.
