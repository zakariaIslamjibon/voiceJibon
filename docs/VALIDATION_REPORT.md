# Native Windows evidence · 22 December 2026

Code revision a4fe7b0. Two isolated voiceJibonPreview installations used clean databases. One used the already available English Piper files. The other verified Home without packs. No account, private recording, reference collection or training was involved.

## Results

| Check | Outcome |
|---|---|
| Release build | dotnet build VoiceJibon.sln -c Release --no-restore passed with zero warnings and errors |
| Desktop | dotnet test tests/VoiceJibon.Tests -c Release --no-build passed 56, skipped the live release feed, failed zero |
| Development | python -B -m unittest scripts.test_development passed seven |
| Isolated engine | python -B -m pytest ai-engine -q --ignore=ai-engine/test_speaker.py -k "not train and not real and not swara_worker" passed 24, skipped six, deselected two, one Starlette deprecation warning. Model environment variables unset |
| Local inference | Same English script at 1.00 and 1.15 speed plus a short take. Short selection displayed 1.96 s and its WAV decoded to 1.9563 s. Full take 4.38 s |
| Fixed regression | Select 1.9331 s after 4.46 s. Reject a late completion and preserve source, project, script, voice, settings and filename across four extensions |
| Draft | Mixed script unchanged, start 9, length 8, offset 210. Reopened database matched text, position, 1.15 speed, 250 ms pause and voice |
| Dialog dismissal | Pack review, cancellation, history, compare, export and compact compare preserved route, focused element and take |
| Performance | Process start to review entry 5736 ms with Piper and 6314 ms without packs. In the primary run 27 route plus synchronous layout samples ranged from 27.8 to 150.3 ms with a 56.0 ms median. Desktop working set 212.7 to 375.2 MiB including captures. No separate engine memory or first-paint timing |

The export dialog was inspected and dismissed. The selected source then went through the existing render path to an isolated destination. No OS picker action or auditory judgment is claimed. The error capture used an absent file. No forced inference failure was recorded.

## V3 recovery verification

The retained V3 report has 55 pages, ten internal review links and 38 original captures. All screenshot and PDF digests matched. The previous final build and the branch at 06f2ccb have identical application and test sources.

The isolated V3 Windows preview reopened after a process restart. Resume script restored the saved title and the 66-character source. The database retained the English voice key. History showed the short, faster and original takes. Escape closed History and the command palette, Alt+Left returned to Home and Ctrl+K opened search. The observed accessibility focus did not reliably move after Tab or Shift+Tab. Repeat with physical keyboard traversal before accepting keyboard accessibility.

The exported WAV and selected short take had identical decoded PCM bytes across all 43,137 mono samples at 22,050 Hz. Neither longer take matched. The compact 734 by 651 view still requires vertical scrolling to reach Generate speech with playback open. This is a refinement item.

## Windows and accessibility

| Outer size requested | Measured client at 100 percent |
|---|---|
| 1280 x 720 | 1264 x 711 |
| 1366 x 768 | 1350 x 759 |
| 1600 x 900 | 1584 x 891 |
| 1920 x 1080 | 1904 x 1071 |
| 2560 x 1440 and 3840 x 2160 | Both capped at 1924 x 1091 |
| Maximized | 1920 x 1032 |

The sweep used six targets and five logical size divisors. All 30 outer content extents stayed within their viewport width. The smallest client was 624 x 351. Vertical scrolling is expected. Actual desktop scale was 1.0. Physical QHD, 4K, 125 to 200 percent Windows scaling, multi-monitor behavior, Narrator, high contrast, reduced motion, large text, physical keyboard traversal and live Bengali IME composition remain open. Windows high contrast was off. Theme tests and light and dark captures do not certify accessibility.

## Local recovery

Reuse output/pdf/voiceJibon-native-ui-review-v3.pdf, output/screenshots/native and output/reports/native-v3. The latter holds measurements, resize readings, checks, inventory and SHA-256 manifests. WinUI captured the client or active dialog. System caption buttons and external overlays are outside these images. All 55 report pages were rendered for review.

For an approved repeat, publish the desktop project to a fresh ignored directory with -c Release -p:VoiceJibonUITest=true -p:VoiceJibonDesignReview=true. Set VJ_PILOT_REVIEW=1 only for the isolated preview. Use an empty preview-data profile. A model-free run stops after the first screen. The full run requires already approved local Piper files in its models directory. Never reuse a personal library. Keep audio, binaries, reports, diagnostics and models local.

## Distribution review

No dependency, license or engine change. NuGet reported no known issues for the restored transitive graph. The optional Python pins and DirectML check returned no advisory. The base pin audit reported CVE-2026-137940 for existing Pillow 13.0.0 without a fixed version in that output. Recheck the advisory, actual reachability and compatible remedies before distribution. No exception or dependency substitution was made. See [distribution controls](Audit.md).
