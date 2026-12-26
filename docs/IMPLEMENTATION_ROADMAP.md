# Implementation roadmap

A milestone remains open until integration, error handling, accessibility, tests, licensing, documentation and user evidence agree. Maintain a working offline preview between changes.

## Active Voice and Music work

Keep the [Signature foundation](design/SIGNATURE_WINDOWS.md) stable. Prioritize reliable speech and export, personal voice and authorized fine-tuning, Bangladeshi Bengali, a rights-cleared Sylheti pilot, audio production, offline music and production readiness. Use the [desktop inventory](VOICE_MUSIC.md) and [task queue](../TASKS.json). Keep unrelated functionality out of primary navigation. Preserve data and dependencies needed by existing users.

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
