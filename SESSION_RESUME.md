# Windows pilot recovery

Branch codex/signature-native-pilot. Last synchronized baseline before this documentation update was 06f2ccb. Use git log -1 --oneline for the current recovery commit. Tested application code is a4fe7b0. The baseline has five native destinations with local speech generation and export. The 489 workflow ledger entries and all 90 Signature views are preserved.

## Current decision

The latest request names V3 and the owner checkpoint. Keep the original 55-page output/pdf/voiceJibon-native-ui-review-v3.pdf and output/screenshots/native intact. Evidence and SHA-256 manifests are in output/reports/native-v3. See docs/VALIDATION_REPORT.md for the restart and sample checks. Do not roll out remaining workspaces, train models, merge or release.

An interrupted Phase 3.5 refinement already had a separate owner brief. Its unfinished shell resources and Home changes are preserved locally on codex/signature-refinement-wip at d0cc636. This is an unverified checkpoint. Do not publish it as V3. If the owner confirms continuation, review that branch and its SESSION_RESUME.md, reconcile these documentation changes, then connect the pending draft indicator and editor dock before the first V4 build. Preserve the existing reports.

## Checks

Use dotnet build VoiceJibon.sln -c Release --no-restore and dotnet test tests/VoiceJibon.Tests -c Release --no-build. See docs/VALIDATION_REPORT.md for isolated Python checks and fresh-profile capture instructions. Keep all model results distinct from isolated tests.

## Open items

At compact sizes the generation action can require scrolling. Tab traversal, real IME interaction, assistive technologies, high contrast, physical DPI changes, the Windows export picker, larger displays and the existing Pillow advisory require follow-up. Next action is owner review or explicit direction on the refinement scope.
