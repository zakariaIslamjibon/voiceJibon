# Windows pilot recovery

## Current checkpoint · 24 December 2026

The new development mandate supersedes the earlier visual hold. No personal approval is implied. Resume the first eligible entry in [TASKS.json](TASKS.json) using [progress](PROGRESS.md) and [speech evidence](docs/SPEECH_EVALUATION.md). Check for changed files, active jobs and remote movement before editing. Preserve the Windows review under output/ui-final and the original main baseline b1dc19e. Use a separate preview profile for all ongoing checks. The newer isolated speech build and evidence are under output/speech-review. Keep audio, models and captures private. Use the current TASKS.json head and compare the recorded revision with origin/main before editing.

## Previous checkpoint · 23 December 2026

The pilot was squash-merged into `main` in [PR #12](https://github.com/zakariaIslamjibon/voiceJibon/pull/12) as `b312a99`. Preserve local edits and use the latest `origin/main` as the base for future changes. b3e6621 preserved the interrupted audio flow implementation. 96ed22f is the tested native UI source. All 45 primary destinations and 45 supporting entries have a [view record](docs/FEATURE_MATRIX.md). The latest design instruction overrides older automatic continuation. Await the owner's visual decision. No remaining primary route needs creation. Do not run workers or begin new backend work.

The interactive x64 preview is output/ui-final/Windows/voiceJibonPreview.exe. Keep the checkout intact. The local Validation folder contains review logs and measurements. See [Windows tests](docs/WINDOWS_VALIDATION.md) and [delivery notes](docs/design/SIGNATURE_WINDOWS.md). Review the original commits in PR #12. Compare the local preview with output/ui-final/Validation/checkpoint.txt when resuming. Its original revision can differ from the squash commit. Preserve local data. Revisit only changed surfaces and unverified physical conditions.

## Historical instructions below

## Active implementation after V9 approval

Use codex/signature-native-pilot. The full product directive supersedes earlier review pauses. At bd0fef3 the inventory had 489 unique workflows and 45 primary plus 45 supporting views, with 17 primary and 32 supporting rows marked native. Do not count menu links as working destinations. Keep local audio, installations and evidence out of Git. No new design review cycle.

Media changes through 3379732, timeline changes at 0f27c2b and the follow-up effects library have passed the scoped native runs. See local output/media-validation/timeline-01 and effects-01. The isolated timeline-02 run adds separate fade edits and gain automation. Developer API and Integrations are live. See output/media-validation/developer-01. The timeline-03 evidence adds caption transfer to the mix. Effects-02 validates typed tracks, gain and export. The timeline-04 run added previous mix recovery with the actual native dialog. The test profile intentionally contains one invalid synthetic track list. Keep it separate. Video Studio was tested in .local/videoB. Use output/media-validation/video-01 for decoded comparisons. The videoC isolated run added two subtitle streams. See output/media-validation/video-02 for the verified bilingual exports. The latest Release desktop result is 132 passed and one skipped. Next follow the first ready entry of TASKS.json. No model changes after the Bengali decoder check. Keep .local/mediaA through mediaF private. The F profile contains the final synthetic run. See output/media-validation/desktop-01 for local screenshots, logs and audio. Use a fresh test profile to rerun. [Evidence](docs/WINDOWS_VALIDATION.md) and [current priorities](TASKS.json). English translation quality failed on Bengali. Keep tracks separate. Check git status and compare the branch head with origin before resuming. No other branch or release is authorized.

## Archive · V9 owner review

Use codex/signature-native-pilot. V8 approved at 262521c. Worker and store 44c7c01. Native work and tests c13d34c. Compare HEAD with the same remote branch and retain unrelated edits. Read [progress](docs/PHASE_4C_2_PROGRESS.md), [measurements](docs/WINDOWS_VALIDATION.md), [limits](docs/KNOWN_LIMITATIONS.md) and [next decision](docs/NEXT_STEPS.md). Wait for feedback before proceeding. This entry supersedes older directions.

The owner PDF is output/pdf/voiceJibon-native-ui-review-v9.pdf, 29 pages, SHA-256 fa9b7484e328d222955553ab1cc5e9311e6cc8a1cefdee988b27fd32da054aef. Keep output/{audio,reports,screenshots}/native-v9, .local/concepts/reportV9.py, .local/v9cpu1, .local/v9gpu1, .local/v9r3 and .local/v9rempty local. The restart harness intentionally withdrew its source. Do not reuse that profile for a new run. Preserve the previous profiles and all model files. If the owner approves a listening pass, agree on the speaker, exact consent, retention and local handling before importing any personal content.

## Archive · V8 owner review

Use codex/signature-native-pilot. The owner approved V7 at fa610a5. Private storage and tests are in 1be4928, native UI and final tests in 32efc46. Compare the current HEAD with the same branch on origin. Preserve unrelated changes. Never force-push. This entry supersedes the in-progress notes below.

V8 completed 44 native captures, five dialogs and 38 horizontal checks. A cold restart restored the draft step, name, description and separately edited Bengali transcript. See [validation](docs/WINDOWS_VALIDATION.md), [remaining limitations](docs/KNOWN_LIMITATIONS.md) and [next decision](docs/NEXT_STEPS.md). No training, backend expansion, main merge or production release. Stop here pending owner approval.

Retain output/pdf/voiceJibon-native-ui-review-v8.pdf, 18 pages, SHA-256 962eef7391dc1b14963dad79c8795728164d7f4ddbdf00182d5cded6ad1c270f. Local-only evidence is in output/screenshots/native-v8 and output/reports/native-v8. The authoring script is .local/concepts/reportV8.py. The completed disposable profile is .local/v8r3. Do not rerun the harness there or publish private evidence. Use a fresh profile if reproduction is necessary.

## Earlier Windows checkpoints

Branch `codex/signature-native-pilot` on origin. V4 application commit `d2dbe35`. V4 validation and recovery documentation is recorded at c2f1dc4. Read `git log -1 --oneline` and compare `git rev-parse HEAD` with `git ls-remote origin refs/heads/codex/signature-native-pilot` before further changes. Never force-push. V3 code a4fe7b0 and recovery 6f081e3 remain in history.

## Phase 3.5 · owner review

Recovered the partial work without replacing V3. 8439ebb covers the five workspace refinements and the offline map. fde8749 covers compact controls, dialog and player checks, startup and native evidence. d2dbe35 covers eight labeled lab examples and themed progress. Release built clean. Desktop passed 62 and skipped the live feed. The isolated engine passed 24 with six skips and two deselections. Seven development checks passed. Separate local Piper tests verified selected short WAV samples, seek, muted playback, cold draft restoration and picker dismissal.

Reuse output/pdf/voiceJibon-native-ui-review-v4.pdf (81 pages, SHA-256 5f68c6fc6e27ade023522168b9ee12fc7bfee37abdc5e097057345b6ad427d8c), output/screenshots/native-v4 and output/reports/native-v4. Preserve the 55-page V3 report. The local authoring source is .local/concepts/reportV4.py. Do not publish local evidence, profile data or model files.

## Checks

Run `dotnet build VoiceJibon.sln -c Release --no-restore` and `dotnet test tests/VoiceJibon.Tests -c Release --no-build`. See [validation](docs/VALIDATION_REPORT.md) for the isolated Python commands, preview flags, timing boundaries, Pillow advisory, IME, hardware, accessibility and scaling gaps. All 90 views and 489 workflow entries remain in scope with no new functional acceptance.

## Phase 4A

The owner approved V4 and authorized five additions only. Keep the branch codex/signature-native-pilot. Use git log -1 --oneline for the latest checkpoint.

Application commits 576eeec and 3f9ab62 deliver the five refinements and five additions. Release built clean. Desktop passed 69 and skipped the live feed. Isolated engine passed 24 with six skips and two deselections. Seven development tests passed. Local Tiny Swara rendered after a live cancellation. Windows Save As matched 68414 and 94257 selected frames in separate Bengali runs. Restart restored draft and voice. See docs/WINDOWS_VALIDATION.md and docs/KNOWN_LIMITATIONS.md.

Keep the 26-page output/pdf/voiceJibon-native-ui-review-v5.pdf (SHA-256 aa371a56162671860c3d9e6acde20e402eeee63fafa3b3fd00fea64e5cb269bb), 41 originals under output/screenshots/native-v5 and evidence under output/reports/native-v5. Preserve the V3 and V4 files.

## Phase 4B

The owner approved V5 and authorized All tools, Quickstarts, Projects, Asset library and Templates only. The initial run in .local/v6r1 used isolated storage. It passed 72 desktop tests with one feed skip. Two script projects retained their voices and selected clips. After the review a live Ctrl+K search reopened a Bengali story. A second Bengali template with a Unicode title survived restart, and the earlier story still reopened with speed 1.15 and its original audio.

Commit 7155f86 covers initial integration. Second review in .local/v6r2 passed 150 outer resize probes, disposable project deletion and linked audio protection. The interactive Windows picker saved a 210342-frame WAV that matched its selected source. Release built clean. Desktop 72 passed and one skipped. Isolated engine 24 passed, six skipped and two deselected. Development checks passed seven. Temporary pack retry verified real download hashes after a simulated timeout.

Final V6 application commit 3793b24. Local evidence is under output/screenshots/native-v6, output/reports/native-v6 and output/audio/native-v6. The 28-page output/pdf/voiceJibon-native-ui-review-v6.pdf has SHA-256 333291937e59da094ba7d0c11ae02d7f1c5e5fa02a0cc6f1da627fd5c589f154.

## Exact next action

Wait for the V6 owner decision. Compare the local and remote feature branch tips before requested changes. Read docs/PHASE_4B_PROGRESS.md, docs/WINDOWS_VALIDATION.md and docs/KNOWN_LIMITATIONS.md. Reuse the evidence unless affected code changes. Retain private files outside Git. No additional migration, backend expansion, training, public release or main merge.

## Phase 4B refinement checkpoint

Continue from the V6 baseline a4a68e7 on codex/signature-native-pilot. The review-only pass uses VJ_PILOT_REVIEW=1 and VJ_PHASE4B_REFINEMENT=1 with both compile-time review flags. Use a fresh disposable preview with authorized local Tiny Swara and LJ Speech files. Never reuse a personal profile. The first pass exposed cropped first-row actions in short windows. The second pass uses tighter list gaps and adaptive player folding. Delete project, delete audio and restore opened on Cancel and preserved the prior selection on dismissal. Five local sample exports matched the source PCM. No Phase 4C implementation or training is authorized.

## V7 · stop for owner review

Application commits 3d5bf49 and 7b56a62. Keep the earlier V6 evidence. The final desktop build passed with no warnings, 79 tests passed and one skipped. Seven development tests passed. Isolated engine results were 24 passed, six skipped and two deselected. See docs/WINDOWS_VALIDATION.md for the separate installed-model pass, the earlier interactive restart and recovery checks and unqualified device configurations.

The 19-page output/pdf/voiceJibon-native-ui-review-v7.pdf has SHA-256 a7892c0855a9b5d12daacc33aca89ba4b5339c7e38fd324e7a151b32d04185f7. Preserve output/screenshots/native-v7, output/reports/native-v7 and output/audio/native-v7. The private final review profile is .local/v7r3. The audio recovery and keyboard restart interaction used .local/v7r2. Reuse .local/concepts/reportV7.py and evidenceV7.py locally. Do not publish them or rerun a review on a populated profile.

Read docs/NEXT_STEPS.md and docs/PHASE_4C_DESIGN.md. Wait for owner review. Do not train, implement the next batch, merge or release.

The first V7 push was verified at 1dfe9c0. GitHub reported one moderate default-branch alert. The GitHub CLI had no signed-in session to compare it with the local Pillow finding. Treat the relationship as unknown. See BLOCKERS.md. Verify the current branch tip after this documentation checkpoint.

## Phase 4C.1 in progress

Owner approved V7 at fa610a5. Scope is Dataset Manager and Voice Rights only, alongside the two editor refinements. The additive SQLite migration, private media, revision and permission checks and seven isolated tests are in place. Desktop suite passed 86 and skipped the live feed. Continue with the WinUI workspace, isolated native review, V8 PDF, evidence and branch sync. No training, remaining four workspaces, main merge or release.

## Phase 4C.1 native checkpoint

Continue from 1be4928 plus the native workspace commit on this branch. Release built without warnings. The isolated desktop suite passed 90 with the live-feed check skipped. The V8 preview completed with 44 captures and 38 layout samples. A second process resumed at Voice rights with the saved Bengali description and transcript intact. Use output/screenshots/native-v8 and output/reports/native-v8 for the PDF. The disposable V8 profiles are local only. Remaining work at this checkpoint is the review PDF, ledger and documentation reconciliation, branch checks and authorized sync. Stop before Phase 4C.2.
