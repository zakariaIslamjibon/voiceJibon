# Milestone log

## 2026-12-20 · Runner integration and Bengali speech

The runner verified and pushed 480eea4. [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/50637590205) passed. The live detached task selected bn-numbers but could not run a shell under the nested Windows sandbox. It produced no edits. Recorded the blocker and added a preflight check. Continued implementation in the existing desktop session.

Implemented Bengali number normalization and selected abbreviation expansion. Twelve offline fixtures passed. The separate MMS and Zipformer run produced the three target phrases in [speech evaluation](docs/SPEECH_EVALUATION.md). Full date, unit, phone and listener coverage remains open.

Read [implementation status](IMPLEMENTATION_STATUS.md) for historical evidence and [the coverage ledger](docs/FEATURE_PARITY_MATRIX.md) for acceptance status. A runner turn does not count as a verified feature.

## 2026-12-20 · Windows 0.2.0 preview

[Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/50635377933) passed. [Four public assets](https://github.com/zakariaIslamjibon/voiceJibon/releases/tag/v0.2.0-preview.1) matched local copies. Upgraded the development machine from 0.1.0. No previously hashed data files changed. Verified both package digests and 7,950 installed files. The local build predates the acceleration commit and embeds the earlier revision suffix. The installed worker passed bilingual synthesis and recognition with isolated test packs. On synthetic English takes, one CUDA epoch reduced held-out loss from 0.30303 to 0.30190. The trained profile generated new speech. Live feed and offline desktop tests passed together (16). See [limitations](KNOWN_ISSUES.md).

## 2026-12-20 · Development controls

Codex CLI 0.179.0-alpha.5.1 on Windows 11 successfully returned a test marker from an earlier read-only thread using its explicit ID. The fresh-session subagent flag was rejected on resume and is now omitted there. A second PowerShell start returned code 2 while the lock was held. Stop interrupted a test process, code 3. Resume with verification enabled passed lint, seven runner checks, isolated Python tests, Release build and desktop tests. No product coverage is inferred from development controls.
