# Windows design review · 2026-12-21

Scope covers the original desktop application. This is a development milestone. Design acceptance remains open.

## Reproduction

Use a new empty output folder in the checkout for every inspection. Run the preview executable without entering any data until the sweep finishes. The two build properties together enable the review harness. Ordinary builds omit the capture code.

```powershell
dotnet publish src/VoiceJibon.Desktop -c Release --no-restore -p:VoiceJibonUITest=true -p:VoiceJibonDesignReview=true -o .local/review-build
```

Launch voiceJibonPreview.exe from that directory. The review skips a pre-existing database. Look under preview-data/voiceJibon/review for measurements.csv and PNGs. Keep these artifacts private. Each image captures the XAML viewport, excluding the Windows title bar and offscreen content. The measurements include an intentional 180 ms settling delay, UI construction and bitmap rendering. Do not treat them as navigation latency.

## Results

| Check | Evidence | Limit |
|---|---|---|
| Baseline aa0c3fd | Release build clean, 21 desktop tests passed, 1 live skipped. Python and runner 35 passed, 9 skipped | Isolated tests |
| Design milestone | Release build with zero warnings and errors. 38 desktop passed, 1 live skipped. Ruff clean. Python and runner 35 passed, 9 skipped | Separate opt-in live release check failed. GitHub API returned 403 with no anonymous quota. Test client dependency deprecation remains |
| Render sweep | 26 destinations × Light, Dark and System. Checked 78 PNG dimensions and reviewed contact sheets. Light and Dark 1144 × 761. System resolved light at 674 × 621. Scale 1.0. Capture interval 219–587 ms | No main viewer exceeded viewport width by over 1 pixel. This does not rule out local clipping or cover every state |
| Keyboard | Ctrl+K, district search and Enter opened Regional voices. Ctrl+K opened Flows and Caption review. Ctrl+Enter originally inserted a line in the script. Corrected preview key handling | Tab and focus traversal need screen-reader validation |
| Generation | Retest of Ctrl+Enter retained 27 input characters and produced one mono WAV containing 42,625 samples at 22,050 Hz, 1.933 seconds. Jobs and player appeared | Synthetic English speech, no subjective rating |
| Caption review | Two sentences synthesized and transcribed locally. Cue boundaries 0, 1.8 and 4.2 seconds. Searching for bridge showed 1 of 2 and cue 2 moved playback to 1.8 seconds. The recognizer misheard quiet at dawn as quite a dorm | Recognition quality and export acceptance remain open |
| Saved edits | Reopened the generated clip and both cues in a second isolated profile with zero packs. Collapsed source settings left both cues visible. Edited the first cue with English and Bengali, tabbed away and independently verified stored text, both timestamps and untouched second cue | No claim of multiline export, speaker accuracy or subtitle sync |
| Flow editor | Added Write script and Translate and inspected visible port labels, undo and zoom. Player retained the previous real audio | No graph execution |
| Separate model checks | test_swara_worker and test_real passed in 58.42 s using local qualification packs | No new model research or training |
| Dependencies | No known NuGet advisories in restored graph. Indexed Python, DirectML and normalized CUDA pins checked. CPU Torch local wheel skipped by direct package lookup | No native binary clearance |

Earlier inspection exposed a blank timeline, empty-book render action and speech commands active without a model. Added import and draft paths, removed the empty book render command and gated narration on installed packs, text and terms. Tested narrator readiness and eight groups containing 64 distinct district names. Previous 489 workflow evidence records and 595 protocol records retain their acceptance dates.

## Open checks

System high contrast, Narrator, large text, display scaling beyond 100%, multiple monitors, cold startup, media-heavy stress, all error paths and populated specialist views need separate evidence. The automation focus report sometimes differed from the visible caret. Check focus announcements explicitly. See [remaining designs](SCREEN_INVENTORY.md). No readiness claim for new engines, enterprise administration or production release.
