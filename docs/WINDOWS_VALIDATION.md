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
