# V5 validation limits

- The test account lacked a configured Bengali IME. Unicode input, undo and redo were exercised outside live composition. Full keyboard traversal, Narrator, contrast themes, reduced motion, larger Windows text, physical high DPI and large displays remain open.
- Muted playback and sample checks leave intelligibility and pronunciation ungraded. Mixed text was retained and compatibility checked. Long mixed speech, standard accent qualification and regional voices remain open.
- No authorized microphone session or populated personal library was available. Hardware levels, pause, resume, recovery, reference removal and associated data cleanup still need a consented disposable profile. Voice Lab guidance and review examples provide no training or evaluation evidence.
- No new download, download retry, destructive pack removal or take deletion was completed. Confirmation dismissal was tested. Background tasks end with the session. The live release feed was skipped.
- NuGet reported no known vulnerable package in the restored graph. The indexed Python base audit flagged Pillow 13.0.0 under [CVE-2026-137940](https://github.com/python-pillow/Pillow/security/advisories/GHSA-rr9w-vmjp-9cg9). The maintainer lists versions through 13.0.0 as affected by an ImageMath integer division or modulo crash. The listed fix is 13.1.0. The configured index offered only through 13.0.0 at review time. Locks remain unchanged. Before distribution, check availability, verify compatible wheels, regenerate locks and rerun image and engine tests. This audit does not cover every native binary.

See [Windows validation](WINDOWS_VALIDATION.md) for test scope. No release is authorized.
