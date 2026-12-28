# Changelog

## Unreleased

- Kept grouped quantities with Bengali units, expanded code and mobile digit groups, and added a project pronunciation option for Bengali endings and access labels. Refined quiet transitions inside mixed narration.

- Added optional speaker pauses to episodes and their backups. Preserved selected turns across cancellation, late results, project changes and relaunch.
- Kept supported Bengali name initials together after titles and rejected damaged WAVs before replacing active playback.

- Smoothed Bengali and English language changes within sentences. Preserved sentence and paragraph pauses and corrected false breaks after common English titles before names.
- Added a project pronunciation option for twelve common English words in Bengali sentences. Missing mixed voice packs now open at the required model.

- Keep a number and Bengali unit in the same voice after an English label in mixed speech.

- Match Voice Library choices to the spoken text after pronunciation rules. Save the chosen language, preserve the selected recording and flag earlier takes after voice changes.
- Keep dotted Bengali name prefixes with the following name and pronounce exact hundreds more clearly before counts and measurements.

- Allow Bengali voice selection for scripts containing Celsius and Fahrenheit symbols without requiring an English pack.

- Show overall progress during paragraph generation, including restored paragraphs. Reopening the project with unchanged settings retains completed original takes.
- Improve Bengali readings of joined dialogue, times and temperatures. Filter Tiny Swara output during conversion to 22,050 Hz to preserve high frequencies and suppress aliasing.

- Recover a finished original paragraph after an interruption before library save. Preserve unrelated recordings.
- Read six additional Bengali measurement spellings without splitting the sentence at abbreviation dots.

- Save named listening positions on original speech, jump after restart and export the complete selected recording.
- Read legacy speaking speeds across Windows decimal formats. Cancel obsolete reading lookups and stream audio identity checks.

- Restore unnamed speech projects, the selected reading and a saved comparison. Recover interrupted history deletion safely.
- Improve Bengali monetary readings. Use explicit MP3 and Vorbis settings on export.
- Add local permission withdrawal for legacy references and reject raw reference export.
- Estimate training time from recent stable epochs. Keep the active Windows inventory focused on Voice and Music.

Restore the training graph, epoch report and selected takes with the active checkpoint. Show a warning if its report is unavailable. Trained playback switches off before training and restore.

Studio reports RMS and peak levels, sustained quiet passages and near-full samples. Jump to the longest pause or first high sample without changing trim settings.

Show peak, near-full-scale samples and quiet windows for held-out audio during multi-take training. Reject an entirely quiet validation render before checkpoint replacement.

Prepare narration incrementally and report progress using original script offsets. Added an opt-in mixed-language cancellation and recovery test.

## 0.2.1-preview.1 · 2026-12-20

Added a separately downloaded Tiny Swara Bengali pack with two CPU voices and rate control, a local API check with real audio and an isolated WinUI test build.

Expand Bengali numbers and common title and unit abbreviations before voice generation. Limit the size of expanded phrases. Probe Windows sandbox readiness before dispatching a Codex worker.

Added PowerShell development controls, a dependency-aware queue over the workflow ledger, local checkpoints, explicit Codex session recovery and publication checks for independently reviewed source commits.

## 0.2.0-preview.1 · 2026-12-20

Added opt-in DirectML speech inference and CUDA training, CPU recovery and device status in Settings. Kept embedding and training feature extraction on CPU after a native DirectML crash. Added local acceleration qualification tests and versioned Windows package output.

Added multi-take decoder training, a held-out recording, input checks, per-epoch validation, resumed training and a previous-version backup.

Added a Python speech client and command line, isolated job workspaces, an installed-file comparison tool, WebSocket access tests, EPUB ordering and traversal tests and an opt-in check of release channels. Added an opt-in bilingual speech evaluation and documented Bengali script failures. Added optional offline Bengali captions via Zipformer and a long-clip regression test.

## 0.1.0-preview.1 · 2026-12-20

Initial public source preview with native Windows navigation, speech and waveform playback, optional local models, reference conversion, experimental decoder tuning, Whisper captions, audio editing, timeline, chapter rendering, project storage and release lookup. Added per-user MSI and portable build scripts, dependency inventory, coverage ledger and verification guides. Fixed missing compiled XAML resources in the publish folder. Kept model weights and binary builds outside the repository.
