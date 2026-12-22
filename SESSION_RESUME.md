# Windows pilot recovery

Branch codex/signature-native-pilot. Last synchronized baseline before this documentation update was 06f2ccb. Use git log -1 --oneline for the current recovery commit. Tested application code is a4fe7b0. The baseline has five native destinations with local speech generation and export. The 489 workflow ledger entries and all 90 Signature views are preserved.

## Phase 3.5 · native refinement

The owner authorized Phase 3.5 on this branch. V3 remains in output/pdf. The four unfinished source changes at d0cc636 were reapplied without overwriting V3 documentation. Last commit at this checkpoint is 6f081e3. Use git log -1 --oneline to identify the current tip.

Started the fixed generation footer, numeric speed, draft feedback, selected player and export refinements. Build pending.

Next action: Build and check native controls, complete voice discovery, local map and recording surfaces, capture and iterate, then deliver V4.

## Checks

Use dotnet build VoiceJibon.sln -c Release --no-restore and dotnet test tests/VoiceJibon.Tests -c Release --no-build. See docs/VALIDATION_REPORT.md for isolated Python checks and fresh-profile capture instructions. Keep all model results distinct from isolated tests.

Keep the V3 evidence, all 90 design views and 489 workflows. No further migration, training, release or merge before approval. See docs/VALIDATION_REPORT.md for environment limits.
