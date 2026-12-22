# Windows pilot recovery

Branch codex/signature-native-pilot. Last synchronized baseline before this documentation update was 6f081e3. Use git log -1 --oneline for the current recovery commit. V3 application reference is a4fe7b0. The baseline has five native destinations with local speech generation and export. The 489 workflow ledger entries and all 90 Signature views are preserved.

## Phase 3.5 · native refinement

The owner authorized Phase 3.5 on this branch. V3 remains in output/pdf. The four unfinished source changes at d0cc636 were reapplied without overwriting V3 documentation. Last commit at this checkpoint is fde8749. Use git log -1 --oneline to identify the current tip.

Native checks and two correction cycles are complete. fde8749 covers 49 native captures, local render, picker cancellation, restart and matching short WAV samples. Eight additional Voice Lab examples are design-only, gated by VJ_LAB_EXAMPLES=1 with a fresh, model-free test profile. Teal progress verified after a theme correction. Release build clean, 62 desktop passes, one skipped.

Next action: Finish the 81-page V4 review and documentation. Verify the branch diff before feature-only synchronization.

## Checks

Use dotnet build VoiceJibon.sln -c Release --no-restore and dotnet test tests/VoiceJibon.Tests -c Release --no-build. See docs/VALIDATION_REPORT.md for isolated Python checks and fresh-profile capture instructions. Keep all model results distinct from isolated tests.

Keep the V3 evidence, all 90 design views and 489 workflows. No further migration, training, release or merge before approval. See docs/VALIDATION_REPORT.md for environment limits.
