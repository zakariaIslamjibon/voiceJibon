# Windows pilot recovery

Branch `codex/signature-native-pilot` on origin. V4 application commit `d2dbe35`. V4 validation and recovery documentation is recorded at c2f1dc4. Read `git log -1 --oneline` and compare `git rev-parse HEAD` with `git ls-remote origin refs/heads/codex/signature-native-pilot` before further changes. Never force-push. V3 code a4fe7b0 and recovery 6f081e3 remain in history.

## Phase 3.5 · owner review

Recovered the partial work without replacing V3. 8439ebb covers the five workspace refinements and the offline map. fde8749 covers compact controls, dialog and player checks, startup and native evidence. d2dbe35 covers eight labeled lab examples and themed progress. Release built clean. Desktop passed 62 and skipped the live feed. The isolated engine passed 24 with six skips and two deselections. Seven development checks passed. Separate local Piper tests verified selected short WAV samples, seek, muted playback, cold draft restoration and picker dismissal.

Reuse output/pdf/voiceJibon-native-ui-review-v4.pdf (81 pages, SHA-256 5f68c6fc6e27ade023522168b9ee12fc7bfee37abdc5e097057345b6ad427d8c), output/screenshots/native-v4 and output/reports/native-v4. Preserve the 55-page V3 report. The local authoring source is .local/concepts/reportV4.py. Do not publish local evidence, profile data or model files.

## Checks

Run `dotnet build VoiceJibon.sln -c Release --no-restore` and `dotnet test tests/VoiceJibon.Tests -c Release --no-build`. See [validation](docs/VALIDATION_REPORT.md) for the isolated Python commands, preview flags, timing boundaries, Pillow advisory, IME, hardware, accessibility and scaling gaps. All 90 views and 489 workflow entries remain in scope with no new functional acceptance.

## Phase 4A

The owner approved V4 and authorized five additions only. Keep the branch codex/signature-native-pilot. Use git log -1 --oneline for the latest checkpoint.

The five existing desks and five Phase 4A routes are connected. Fresh runs .local/v5r2 and v5r3 verify Bengali and missing pack behavior. Release built clean with 69 desktop passes, one skipped. Native picker output in .local/v5export matches all 68414 samples of Riverbank. See output/reports/native-v5/export-proof.txt.

## Exact next action

Finish compact and task refinements, check final build, evidence and branch, complete the V5 PDF and synchronize.

Keep all generated audio, screenshots, local profiles and PDFs outside version control. Do not train, start a wider migration, release or merge.
