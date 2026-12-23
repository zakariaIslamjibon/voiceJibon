# Open media checks

The current [native design](design/SIGNATURE_WINDOWS.md) has a single picture stream and one replacement soundtrack. Flows run a bounded linear chain. Collections use one label. Generation briefs and agent rehearsals are manual. Session-only settings or references can be lost when the app closes. Save exportable text explicitly. See [tested boundaries](WINDOWS_VALIDATION.md).

- Whisper Tiny produced unrelated English for a Bengali source. Check all text manually. Keyterms, speaker identification, rich subtitle styles and automatic video translation remain open. Video Studio supports manual replacement on a single stream. Additional codecs, styling and hardware playback of selectable captions need testing.
- Dubbing fits duration by accelerating or padding speech. Check intelligibility, cue edges and timing by ear. The podcast editor starts from a prepared script. Timeline editing remains mono.
- Multi-take training adjusts a limited decoder subset on authorized ordinary references. The private dataset permissions do not authorize training. Older reference files and checkpoints remain readable locally. Synthetic speech established execution only.
- Physical microphone capture, full picker and dialog interaction, live Bengali IME, Narrator, contrast themes and higher display scaling need interactive checks. See [Windows evidence](WINDOWS_VALIDATION.md) and [security](Audit.md).

## Archive · V9 open checks

- [Conditioned Bengali speech](REFERENCE_CONDITIONING.md) ran with synthetic references. No personal speaker, identity, accent, noise classifier, cross-speaker consistency, intelligibility rating, prosody panel or naturalness benchmark. Human review of numbers, English switches, long pauses and likeness is still needed. No regional claim.
- [New profile payloads](VOICE_PRIVACY.md) use current-user DPAPI. Existing source recordings, transcripts, drafts and temporary staging can be readable. Account transfer, external backups, independent imports, prior exports and recovery after account loss are outside linked withdrawal. Private takes must be exported while selected with the required rights.
- Hardware capture, physical drop, personal reference import, broad codec and data scale coverage, full picker flow for private export, real hardware failure, prolonged memory pressure, Bengali IME, Narrator, contrast themes, text scaling and additional display densities remain open. A cooperative cancellation may wait for an inference call.
- The [Pillow advisory](https://github.com/python-pillow/Pillow/security/advisories/GHSA-rr9w-vmjp-9cg9) still affects the 13.0.0 pin. The 13.1.0 fix was unavailable on the checked index. No suppression or untested override. See [audit](Audit.md).

## Archive · V8 open checks

- [Dataset manager](DATASET_MANAGER.md) stores local claims and a text reference. No document or identity verification, encryption at rest, forensic erasure, global cross-import revocation or link to existing model jobs is provided.
- WAV tones cover the measured local paths. Live microphone capture, physical file drop, other codecs, network or redirected paths, disk exhaustion and scale testing are unqualified. Revisions can increase database size. Recovery needs matching original samples. The library checks availability and length. Deeper verification occurs on quality inspection, playback or authorization.
- IME composition, Narrator, high contrast, text scaling, physical high DPI, speech quality, noise and accent evaluation remain open. The Mixed shortcut eligibility function was tested separately. A model-backed switch was not exercised.
- V8 rechecked the [Pillow advisory](https://github.com/python-pillow/Pillow/security/advisories/GHSA-rr9w-vmjp-9cg9) and [PyPI](https://pypi.org/project/pillow/). Pillow 13.0.0 remains flagged. The listed patched version 13.1.0 was unavailable on the checked index. Keep the finding open. The isolated Python suite also reported Starlette test client deprecation. No dependency versions were changed and no warnings were suppressed.

## Archive · V7 open checks

- Regional authenticity, standard pronunciation, naturalness and mixed-language delivery await [independent listening](BANGLA_VOICE_ROADMAP.md). No live Bengali IME was configured for this account. Unicode entry and search do not establish composition support.
- Narrator, contrast themes, reduced motion, system text enlargement, true high DPI and a second physical display remain unqualified. Keyboard coverage was selective. No authorized live microphone or private voice material was used.
- Only audio is managed here. Music and effects are categories. Starter scripts do not generate other media. Session briefs, flows and unavailable models retain explicit limits. Recovery needs a local standard-format WAV backup. Generated and linked files also require a saved sample match, recorded on a successful nonprivate preview. Older standalone imports without a fingerprint rely on user confirmation. Cloud placeholders, junctions and network paths are excluded. Private references stay out of this flow. Large personal collections and every menu command have not been qualified. A shared take is protected until unlinked. Keep a separate backup before permanent removal.
- The real retry exercised the installer. Native download retry, destructive pack removal and final deletion of an unlinked file through the UI remain open. No populated personal voice management session was performed. V7 compared five WAV renders with their source samples. The full Windows Save As check remains V6 evidence. V5 codec checks remain historical.
- Restored NuGet packages had no known vulnerable versions in the consulted feeds. The base Python audit still flags Pillow 13.0.0 as CVE-2026-137940, alias GHSA-rr9w-vmjp-9cg9. The [maintainer advisory](https://github.com/python-pillow/Pillow/security/advisories/GHSA-rr9w-vmjp-9cg9) lists 13.1.0 as patched. The configured index offered only through 13.0.0 and pip-audit supplied no fixed version. Verify a compatible release and rerun tests before distribution. No dependency lock changed.

## Historical record

# V5 validation limits

- The test account lacked a configured Bengali IME. Unicode input, undo and redo were exercised outside live composition. Full keyboard traversal, Narrator, contrast themes, reduced motion, larger Windows text, physical high DPI and large displays remain open.
- Muted playback and sample checks leave intelligibility and pronunciation ungraded. Mixed text was retained and compatibility checked. Long mixed speech, standard accent qualification and regional voices remain open.
- No authorized microphone session or populated personal library was available. Hardware levels, pause, resume, recovery, reference removal and associated data cleanup still need a consented disposable profile. Voice Lab guidance and review examples provide no training or evaluation evidence.
- No new download, download retry, destructive pack removal or take deletion was completed. Confirmation dismissal was tested. Background tasks end with the session. The live release feed was skipped.
- NuGet reported no known vulnerable package in the restored graph. The indexed Python base audit flagged Pillow 13.0.0 under [CVE-2026-137940](https://github.com/python-pillow/Pillow/security/advisories/GHSA-rr9w-vmjp-9cg9). The maintainer lists versions through 13.0.0 as affected by an ImageMath integer division or modulo crash. The listed fix is 13.1.0. The configured index offered only through 13.0.0 at review time. Locks remain unchanged. Before distribution, check availability, verify compatible wheels, regenerate locks and rerun image and engine tests. This audit does not cover every native binary.

See [Windows validation](WINDOWS_VALIDATION.md) for test scope. No release is authorized.
