# Implementation roadmap

A milestone remains open until integration, error handling, accessibility, tests, licensing, documentation and user evidence agree. Maintain a working offline preview between changes.

## Active Voice and Music work

Keep the [Signature foundation](design/SIGNATURE_WINDOWS.md) stable. Prioritize reliable speech and export, personal voice and authorized fine-tuning, Bangladeshi Bengali, a rights-cleared Sylheti pilot, audio production, offline music and production readiness. Use the [desktop inventory](VOICE_MUSIC.md) and [task queue](../TASKS.json). Keep unrelated functionality out of primary navigation. Preserve data and dependencies needed by existing users.

## Core Voice status · 29 December 2026

**The first local Windows edition is usable for writing, rendering, comparing, editing and exporting original speech.** It has an independent library and unsigned x64 executable. General distribution and human voice quality approval remain open. The immediate priority is a dependable bilingual reading from draft through final export.

The [local edition](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/52444494555) and [selected speech emphasis](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/52445528268) passed their hosted Windows workflows. The [workspace checks](WINDOWS_VALIDATION.md) cover project takes, voice filtering, local track selection and timed transcript tools. Installed-model measurements are recorded separately from continuous integration.

| Local capability | Verified evidence | Remaining gap |
|---|---|---|
| Write and listen | Five offline previews, two Bengali narrators with Piper, six adjustable reading styles, category filters and selected take recovery | English phrases still use a different speaker. Presets adjust delivery controls without learned emotion. |
| Edit and export | Four real readings retained timing and every sample outside the selected interval. WAV export matched after restart. A separate synthetic private profile exercised six formats. | Emphasis changes level within an explicit interval. Automatic word timing and perceptual stress remain open. |
| Personal voice | Local reference conversion, protected profile recovery, cancellation and consent withdrawal using synthetic inputs | Personal likeness, pronunciation and independent listening require authorized evaluation. |
| Train locally | Decoder updates, saved checkpoints, resume and held-out diagnostics on controlled fixtures | Real speaker generalization, professional cloning and regional authenticity are unverified. |

See [the user guide](Manual.md), [native evidence](WINDOWS_VALIDATION.md), [bilingual measurements](SPEECH_EVALUATION.md) and [training evidence](Training.md).

## Delivery order and acceptance checks

| Order | Work | Evidence needed to advance |
|---|---|---|
| 1 · Now | Bilingual cadence and pronunciation, VJ-08.01, 08.05, 08.25 and 08.26 | Reuse the six fixed phrase pairs. Test both Swara voices, soft endings, full English sentences, Bengali names, prices, units and grouped numbers. Preserve the script and user pauses. Report listener findings separately. |
| 2 · Core reliability | Long scripts, interrupted jobs, project switching and delivery, VJ-08.09 and REL-03 | Exercise a long session with limited resources, interruption, recovery and export. Compare the exact selected lossless audio and check encoded duration, signal and failure messages. |
| 3 · Personal voices | Consent, voice comparison, cloning and fine-tuning, VJ-09.01 through 09.04 | Use authorized references and held-out readings. Check withdrawal, rollback and reloading. Measure intelligibility and speaker match independently before a quality claim. Keep synthetic controls available while authorization is pending. |
| 4 · Bangladesh | Bangladeshi Bengali and a rights-cleared Sylheti pilot, BD-01 through BD-07 | Establish corpus rights, native-speaker review, held-out regional scripts and traceable model records. Keep unverified accents unlabelled. |
| 5 · Production tools | Recognition, isolation, voice changes, dubbing, Studio, books and podcasts | Verify complete import, edit, timed render, reopen and export workflows. Include damaged files, silence, long recordings and drift. |
| 6 · Music | Offline music and effects | Qualify a locally usable model and its terms before claiming generation. Verify repeatable editing, playback and export. |

**Release checks apply throughout.** Before distributing Windows binaries, verify physical Bengali input, Narrator, text scaling, high contrast, clean installation, upgrades, rollback, signing and redistribution rights. See [open dependencies](../BLOCKERS.md) and [the source audit](Audit.md). Continue independent implementation when a listener, device or permission is unavailable.

## Evidence inventory at the application checkpoint

| Scope | Total | Verified | Partial | Not started | Research | Blocked separately |
|---|---:|---:|---:|---:|---:|---:|
| [Full ledger](FEATURE_PARITY_MATRIX.md) | 490 | 58 | 206 | 204 | 22 | — |
| [Active Voice and Music](VOICE_MUSIC.md) | 307 | 56 | 174 | 66 | 8 | 3 |
| Speech within active scope | 44 | 28 | 5 | 10 | 1 | 0 |
| Voices within active scope | 23 | 5 | 11 | 6 | 1 | 0 |
| Training within active scope | 38 | 1 | 33 | 4 | 0 | 0 |

The active scope includes 293 retained workflows and 14 focused acceptance checks. It overlaps the full ledger. The last three rows are subsets of the active scope. Counts track evidence for specific cases. They cannot estimate total effort, perceived quality or a release date. The three blocked checks concern Bengali listening, regional authenticity and physical Windows accessibility. Follow [the next executable task](../NEXT_TASK.md) for the current handoff.

## Historical roadmap

This table records the previous work breakdown. Only entries selected in the current inventory remain active.

| Step | Area | Next acceptance check |
|---|---|---|
| 1 | Stabilization | Reproduce local test results from a fresh clone |
| 2 | Public inventory | Map each schema option and overlapping product surface |
| 3 | Design | Complete shared tokens, visual regressions and scaling checks |
| 4 | English UI | Check all runtime and error paths including OS dialogs |
| 5 | Narration | Stress long mixed scripts and validate cancellation cleanup |
| 6 | Cloning | Obtain consented evaluation material and measure similarity |
| 7 | Professional training | Add corpus validation, full speaker adaptation and held-out evaluation |
| 8 | Language quality | Compare Bengali and English intelligibility with authorized listeners |
| 9 | Model manager | Exercise interrupted first-run installs and disk pressure |
| 10 | Audio and recognition | Measure ASR accuracy and export round trips |
| 11 | Studio | Persist independent timelines and test recovery |
| 12 | Dubbing, books and podcasts | Add timing correction, video remux and reliable chapter resume |
| 13 | Music and effects | Qualify licensed text-to-audio inference |
| 14 | Visual media | Measure safe local image and video inference |
| 15 | Avatars | Implement identity authorization and assess lip alignment |
| 16 | Flows | Design typed graphs, constrained execution and task resumption |
| 17 | Producer | Validate local plans with explicit action controls |
| 18 | Conversational agents | Test safe turn handling, retrieval and interruption |
| 19 | APIs and collaboration | Define scoped clients, collaboration roles and data boundaries |
| 20 | New discoveries | Review VJ-28 entries and secondary documentation |
| 21 | Hardening | Complete security, load, keyboard, scaling and Narrator reviews |
| 22 | Deployment | Test upgrades and rollback and verify signed packages |
| 23 | Source and releases | Verify remote CI and release evidence on every milestone |
| 24 | Final audit | Retest each applicable workflow and measure quality independently |
