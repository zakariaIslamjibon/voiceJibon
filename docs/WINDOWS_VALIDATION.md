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
