# Windows validation · Signature V8

Windows x64, 23 December 2026. Phase 4C.1 at 32efc46 includes private storage from 1be4928. [Scope](DATASET_MANAGER.md) and [open checks](KNOWN_LIMITATIONS.md) apply. The owner review is local at output/pdf/voiceJibon-native-ui-review-v8.pdf.

| Check | Observed result |
|---|---|
| Release | dotnet build VoiceJibon.sln -c Release --no-restore succeeded with zero warnings and errors. Separate instrumented WinUI preview used a blank profile. |
| Isolated desktop | dotnet test tests/VoiceJibon.Tests -c Release --no-restore passed 90, skipped one live release feed, failed zero. Eleven tests in DatasetTests.cs. |
| Persistence | Migrated an isolated prior database with a Bengali preference and existing item. No pending migration. Read back a Unicode name, notes, transcript, stable IDs and matching playback PCM. Rejected stale writes. Preserved original WAV bytes. |
| Policy and interruption | Incomplete, future, expired and withdrawn grants and combined unauthorized purposes were blocked. Tests exercised rollback, cancellation, active staging leases, cleanup after interruption and grant changes across copies. No real model job ran. |
| Private media | Store tests covered archive, restore, replace, remove, deletion with shared history and the final unshared purge. A damaged same-size blob, missing media, corrupt source, wrong recovery and duplicate batch were rejected. |
| Native walkthrough | Two generated six-second tones imported together. A muted WaveOutEvent advanced and paused. Transcript, removal, deletion, withdrawal and history dialogs were captured and dismissed. Cancel had focus for destructive confirmations. Store withdrawal affected both copies linked to one grant. A deliberately missing test blob was flagged and restored. No private items or takes appeared in the ordinary library. A separate public tone tested the short editor. |
| Interactive checks | Ctrl+K navigation, Tab focus, Bengali name and description entry, picker cancellation and WAV import, transcript editing and incomplete permission validation. On the final cold restart the draft reopened at step two. Back showed the saved description. A separate collection retained the edited Bengali transcript. Text was inserted via desktop automation. Live IME composition remains open. |
| Desktop sizes | 44 PNGs, including five dialogs. 38 root-bound samples at scale 1.0 ranged from 624 × 351 to 1920 × 1032. All had zero horizontal scroll and the measured body stayed within the root. Reviewed light and dark, compact and maximized. Explicit workspace sizing corrected a clipped maximized action column. Shorter labeling and flexible field height fixed compact permission input. The shortest player-open editor displayed two complete Bengali lines. |
| Timing | One instrumented session reached the review entry at 6750 ms from process start. Idle sample 219.8 MiB. Library navigation and synchronous layout took 27.9 ms excluding asynchronous loading. This is a single sample, with no performance guarantee. |
| Regression | Isolated engine tests passed 24, skipped six, deselected two with one Starlette deprecation. Seven development tests passed. No model inference or training test. Mixed eligibility passed policy tests only. |
| Coverage | ID 13 brings Signature to 16 of 45. Nine existing partial entries in group 10 have new evidence. Totals remain 7 verified, 185 partial, 275 not started and 22 researching out of 489. No promotion based on capture alone. |

## Reproduce the local review

Publish src/VoiceJibon.Desktop in Release with VoiceJibonUITest=true and VoiceJibonDesignReview=true to a fresh private directory. Set VJ_PILOT_REVIEW=1 and VJ_DATASET_REVIEW=1 for just that process. Use a blank preview-data profile only. The harness creates synthetic WAVs and removes one of its private test rows for recovery. Inspect review/checks.txt through Finished dataset review and review layout-v8.csv, measurements.csv and the PNGs. Relaunch the same preview without flags for interaction checks. Do not use personal profiles or recordings.

The isolated Python command was python -B -m pytest ai-engine -q --ignore=ai-engine/test_speaker.py -k "not train and not real and not swara_worker" without VJ_MODELS or VJ_ROUNDTRIP. Development checks used python -B -m unittest scripts.test_development. The local evidence directories are output/screenshots/native-v8 and output/reports/native-v8. All 18 PDF pages were rendered and inspected. The PDF renderer logged missing display fonts for unrelated families. English text and the native Bengali captures displayed correctly.

## Archive · Windows validation · Signature V7

Windows x64 WinUI 3. Application checkpoint 3d5bf49 and final short-window adjustment 7b56a62. The V6 archive below preserves earlier evidence. Review the [open checks](KNOWN_LIMITATIONS.md) and [proposed source workflows](PHASE_4C_DESIGN.md).

## Reproduction boundary

Use the Release build and isolated tests separately from installed-model validation. For native capture publish the desktop with VoiceJibonUITest and VoiceJibonDesignReview true to a **new private folder**. Only use a blank preview-data profile and verified local Tiny Swara and Piper LJ Speech files. Set VJ_PILOT_REVIEW=1 and VJ_PHASE4B_REFINEMENT=1 for that preview process. It creates temporary projects and deliberately removes its own newly imported copies to test recovery. Never run against a personal profile. No microphone use, private reference material, downloads or training are needed.

| Check | V7 result |
|---|---|
| Release build | dotnet build VoiceJibon.sln -c Release --no-restore succeeded with zero errors and warnings. This was a local build only. |
| Desktop regression | 79 passed, one live release-feed skip. Seven new recovery cases cover matching WAV, staged copy isolation, link and overwrite races, invalid input, cancellation, protected media and app-private sources. |
| Isolated Python | 7 development checks passed. Engine passed 24, skipped 6 and deselected 2 with test_speaker.py excluded and the filter 'not train and not real and not swara_worker'. Starlette emitted a test-client deprecation. |
| Native surface | 51 WinUI PNGs including three active dialog captures. Final pass measured 2,656 ms to the first visible callback and 4,334 ms to interactive callback. Working set was 210.4 MiB at the post-health idle sample. These are single preview observations, without a performance guarantee. |
| Compact behavior | Two initial issues were reproduced. Row controls were cut off at 624 x 451 DIP and the first line was obstructed at 624 x 351 DIP. Tighter gaps and an adaptive dock now expose the first action at 451 DIP. At 351 DIP title and editing tools move into the expander, one full Bengali line fits and longer content scrolls. |
| Windows sizing | 360 probes across All tools, Quickstarts, Create speech, Projects, Asset library and Generation history, each with and without the shared player. Measured dock height agreed with selection in all rows. No horizontal excess in the outer scroll viewer. The smallest positive content viewport height was 143 DIP. These measures cannot exclude every inner clipping or keyboard issue. |
| Physical versus simulated | Rasterization scale 1.0. Maximized client 1,920 x 1,032 DIP. Light and dark compact views captured. Requested 1,280 x 720, 1,366 x 768, 1,600 x 900, 1,920 x 1,080, 2,560 x 1,440 and 3,840 x 2,160 divided by 1, 1.25, 1.5, 1.75 and 2. Measured client range 624 x 351 to 1,924 x 1,091 DIP. Windows constrained some sizes. The probes simulate available space. Enlarged Quickstarts labels use 150% local TextBlock sizes only. |
| Keyboard | In the final preview a Bengali Quickstart opened the New project dialog. Escape returned to the row. Tab placed the visible focus ring on the English row, Enter opened its dialog and Escape dismissed it. The review logged Cancel and Close default for project deletion, audio deletion and recovery. All three retained route, selection and prior focus on dismissal. |
| Interactive recovery | In the second preview Ctrl+K opened Asset library. Locate file opened the Windows picker. Selecting the matching local WAV and choosing Restore copy returned playback controls. A live Enter press with Cancel visibly focused dismissed deletion. The recording remained and reappeared after restart. No destructive UI confirmation was accepted. |
| Bengali editing | A mixed multiline draft survived project creation. An additional Unicode edit with conjuncts, punctuation, Bengali digits and English was saved with Ctrl+S. A cold relaunch and reopen restored the 107-character script and selected take. A mismatched voice disabled generation. Live IME composition and assistive technology are pending. |
| Real models | All five installed files matched catalog SHA-256 values. Tiny Swara F/M and Piper LJ Speech rendered five local examples. The dialogue joins two Bengali voices and the switch uses a separate English utterance. No single-voice language switching, listener score or regional qualification is claimed. |
| WAV and links | PCM matched source audio in all five WAV renders. The final files contained 102959, 103900, 132360, 101284 and 116453 frames in order. Track 05 had one full-scale sample at 2.304 seconds. Audibility is unassessed. Reopening the narration selected the correct export path. Shared deletion was rejected. The full Windows Save As test was in V6. |
| Dependency review | The restored NuGet graph reported no affected packages. Base Python audit still reports Pillow 13.0.0. The maintainer lists 13.1.0, unavailable on the configured index. No suppression or dependency changes. |

Private evidence resides under output/screenshots/native-v7, output/audio/native-v7 and output/reports/native-v7. The latter includes checks.txt, measurements.csv, layout-probes.csv, listening.csv, build and test logs and the PDF hash. The V7 PDF includes native images and clearly separated proposal drawings. All remain local.

# Windows validation · Signature V6

The final native captures use 3793b24 in an isolated x64 WinUI preview. The earlier pass used 7155f86 for interactive template creation and restart. Use the build and isolated test commands in the archived V5 section below. Publish the desktop project with VoiceJibonUITest and VoiceJibonDesignReview true into a new ignored directory. Use only a blank preview-data profile with authorized, catalog-verified Tiny Swara and LJ Speech files. Set VJ_PILOT_REVIEW=1 and VJ_PHASE4B_REVIEW=1 only for this process. The Windows client still uses the existing local engine. The native run creates disposable items and must never target personal storage.

## Measured results

| Check | Result |
|---|---|
| Release x64 | Build succeeded with zero warnings and errors. First-pass WinRT collection warnings were corrected |
| Desktop | 72 passed, zero failed, one live feed skip. Includes draft migration, Unicode, shared media, template language and deletion guards |
| Development | 7 passed |
| Isolated engine | 24 passed, six skipped, two deselected. Starlette test client deprecation warning |
| Native scope | All 15 destinations captured in light. Five additions also captured in dark and short windows. 43 original client and dialog PNGs |
| Resize probes | 150 measurements, zero outer horizontal overflows across the five new views. Actual scale 100%. Window sizes simulated 125%, 150%, 175% and 200% |
| Startup | One populated-pack run reached visible and interactive callbacks at 2.375 and 4.061 s. Health took 1.866 s. Healthy review entry at 6.115 s. Idle sample 208.1 MiB |

For requested 1280 × 720, 1366 × 768, 1600 × 900 and 1920 × 1080 at divisor one, the measured clients were 1264 × 711, 1350 × 759, 1584 × 891 and 1904 × 1071 DIP. Both 2560 × 1440 and 3840 × 2160 were capped at 1924 × 1091. At 624 × 451 the revised history shows the first row and its actions with the player closed. Extent measurements cannot certify every child or mixed DPI behavior.

## Interactive native checks

- Ctrl+K, a Bengali search and Enter opened the saved story. Using Bengali announcement created a separate project with a Bengali name and digits. After restart the announcement survived and the previous story reopened with 1.15x speed, Tiny Swara F and the same selected recording.
- On the final build, the project menu duplicated the story. Both names appeared on the shared audio row. Removal was absent from its menu. Tab and Shift+Tab visibly moved focus between the row menu and the export notification. UI Automation sometimes reported stale focus.
- Asset library export through Windows Save As produced a Bengali filename. The selected source, automated WAV export and picker export matched in decoded PCM, including all 210342 mono frames at 22050 Hz, 16 bits, 9.53932 s. PCM SHA-256 b9cd117ab5e1048cf811966a0a8d5b2018b0ec161eb2d458f48dcfd3dca17453.

## Instrumented client and separate model checks

- The actual local engine acknowledged a Bengali cancellation with no saved take. The next generation succeeded. A second English project exercised switching and restoration of a 250 ms pause, rate and selection. Muted preview advanced to 0.750 s.
- Filter evidence includes a transcription category, Bengali templates, a project favorite, Bengali project and history searches and imported audio. The native dialog checks preserved focus and selection after dismissal.
- Deleting a disposable duplicate through the project store preserved the media. A linked file refused removal. A temporary import was removed from disk, flagged in the library and restored. The unlinked removal dialog was dismissed.
- A separate temporary installer test injected a timeout, verified cleanup and retried the pinned Tiny Swara download over the network. All three files passed the catalog digest check. This did not exercise the native retry button.

Local evidence is under output/screenshots/native-v6, output/audio/native-v6 and output/reports/native-v6. The 28-page owner review is output/pdf/voiceJibon-native-ui-review-v6.pdf. See [open checks](KNOWN_LIMITATIONS.md).

---

## Archived V5 evidence

# Windows validation · Signature V5

Release x64, .NET 10 and WinUI 3. The installed-pack run used 3f9ab62. The empty profile and first interactive History save used 576eeec. Each review used isolated temporary local storage. No personal project, voice recording or external service supplied test content.

## Build and isolated checks

```powershell
dotnet build VoiceJibon.sln -c Release --no-restore
dotnet test tests/VoiceJibon.Tests -c Release --no-build
.venv/Scripts/python.exe -B -m unittest scripts.test_development
.venv/Scripts/python.exe -B -m pytest ai-engine -q --ignore=ai-engine/test_speaker.py -k "not train and not real and not swara_worker"
dotnet list VoiceJibon.sln package --vulnerable --include-transitive
```

Build succeeded with zero warnings and errors. Desktop passed 69 with one live feed skip, including regression coverage of the task journal, time labels and selection. Seven development checks passed. With VJ_MODELS and VJ_ROUNDTRIP unset, isolated engine tests passed 24, skipped six and deselected two. The run emitted a Starlette test client deprecation warning. See [dependency limits](KNOWN_LIMITATIONS.md).

## Interactive Windows checks

- Entered Bengali and English together, performed undo and redo and checked the mixed-script guard. Then entered Bengali only, chose Tiny Swara M, generated locally and observed muted playback to completion. Windows Save As wrote a Unicode WAV filename. Decoded mono 16-bit PCM matched the selected source for all 94,257 frames at 22,050 Hz (4.27469 s). A restart restored the Bengali draft and voice.
- In History a Bengali query returned three results. Tab and Shift+Tab visibly moved focus between Export and Delete. Automation focus metadata occasionally lagged. Windows Save As for Riverbank matched that run's 68,414 frames (3.10268 s). Compare exports with their original source because separate renders can differ.

## Instrumented native runs with real local models

Publish the desktop project in Release to a fresh private directory with VoiceJibonUITest and VoiceJibonDesignReview set to true. Restrict VJ_PILOT_REVIEW=1 and VJ_PHASE4_REVIEW=1 to the isolated process. Use separate empty and populated profiles. The existing Tiny Swara files matched all three catalog hashes. Credit Xeven7 for Tiny Swara (Apache-2.0) and AI4Bharat for Rasa (CC BY 4.0). Piper supplied the English voice. No model download or training was needed.

- Dismissing pack review preserved draft and focus. A voice-library round trip restored 7,209 characters, selection start 13, length 12, scroll offset 230, speed 1.15 and pause 250 ms.
- The engine acknowledged cancellation of live Bengali generation, leaving zero takes. The next Tiny Swara F generation produced 5.88535 s. Muted playback advanced from 1.250 to 1.850 s after seeking. A controlled missing input produced a real failure entry. Dismissing export, delete and pack removal preserved the route, focus and selection.
- A separately rendered Riverbank take decoded to 68,414 frames in all four formats. WAV and FLAC matched PCM exactly. MP3 and OGG normalized dot products against the source were 0.988560 and 0.992415 respectively. These are automated signal checks. Only WAV used the interactive Windows picker.

## Layout and timing

At real scale 100%, the maximized client measured 1920 × 1032 DIP. Short player checks included 734 × 651 and 624 × 451 with Generate and Export accessible. Thirty History probes covered requested 1280 × 720 through 3840 × 2160 at divisors 1, 1.25, 1.5, 1.75 and 2. No horizontal overflow was measured in the outer viewport. Window resizing simulated the larger scale settings. The largest client was capped at 1924 × 1091. These probes cannot certify actual DPI transitions or every child control.

One installed-pack run reached a visible render callback at 2.477 s and an interactive render callback at 3.988 s. Health initialization took 1.865 s. Healthy review entry occurred at 6.034 s. The idle working set sample was 201.9 MiB. Callback timings approximate visibility and readiness.

Local evidence includes output/reports/native-v5 for checks, CSV measurements, PCM comparisons and checksums, output/screenshots/native-v5 for native client and dialog captures and output/pdf/voiceJibon-native-ui-review-v5.pdf for owner review. OS overlays are excluded from those captures.
