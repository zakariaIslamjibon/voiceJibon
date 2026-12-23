# Native Windows evidence · 22 December 2026

## V4 · Phase 3.5 owner checkpoint

Use the local 81-page output/pdf/voiceJibon-native-ui-review-v4.pdf. Pages 5–11 compare seven pairs of native V3 and V4 captures. Pages 12–39 cover five destinations and the audio workflow. Pages 40–47 show design-only Lab examples. Pages 48–69 cover dark appearance and layout, pages 70–74 cover evidence, pages 75–80 retain all 90 scope records and page 81 records the decision boundary.

The 49 base images at fde8749 include a deliberately rejected request and a missing source. The eight additional images at d2dbe35 use read-only lab data in a third model-free profile. The latter revision also fixes the progress foreground observed in a design preview. Test examples are excluded from ordinary builds. Original client and dialog pixels live in output/screenshots/native-v4. See output/reports/native-v4 for checks, measurement tables, inventory and hashes. System borders, caption buttons and the external destination picker are outside the WinUI image captures.

### Repeatable checks

| Check | V4 result |
|---|---|
| dotnet build VoiceJibon.sln -c Release --no-restore | Passed, zero errors and warnings after final theme correction |
| dotnet test tests/VoiceJibon.Tests -c Release --no-build | 62 passed, 1 live release-feed test skipped, 0 failed |
| python -B -m unittest scripts.test_development | 7 passed |
| python -B -m pytest ai-engine -q --ignore=ai-engine/test_speaker.py -k "not train and not real and not swara_worker" | VJ_MODELS and VJ_ROUNDTRIP unset. 24 passed, 6 skipped, 2 deselected, 1 Starlette test client warning |
| Local render, separate from isolated tests | English Piper produced two matching scripts at different speeds and a shorter script. First request to preview took 1913 ms including modal handling |
| Export identity | Full 98,562 vs short 41,345 frames. Short source and exported WAV match byte for byte in decoded PCM, 1.8751 s at 22,050 Hz, mono 16-bit. Synthetic round trips also cover MP3, OGG and FLAC. Selected-source identity on those formats remains open |
| Recovery | Controlled review-only I/O rejection retained the script. The harness cleared the error and submitted a successful render. No worker crash was induced. Dismissing cancellation preserved the live job. Unit tests reject stale, declined and repeat cancellation |
| Persistence | Multilingual draft, selection 9 + 8 and scroll 210 survived navigation. Reopened storage matched voice, speed 1.15 and pause 250 ms. A separate process restart restored the final English draft, speed 1.00, installed voice context and three takes |
| Dialog return | Nine scripted dismissals retained route, take and focus. History, comparison, compact comparison, export, compact export, voice details, pack review, consent and cancellation |
| Playback | A requested 1.25 s seek measured 1.250 s. Playback advanced during a 420 ms muted interval while the take stayed selected. No listening assessment |
| Regional scope | Eight local division geometries, 64 districts and separate speech variety search. Closed rings match all eight list names. Sylhet is the initial selection. No validated regional packs. See THIRD_PARTY_NOTICES.md |

### Interactive Windows and layout checks

In the isolated preview, Escape dismissed a draft replacement, History selected Short take while River at dawn stayed in the editor and Windows Save As showed Short take and WAV. Escape canceled the picker with selection retained. Ctrl+K, Escape and Alt+Left returned to Home. Tab and Shift+Tab did not yield reliable focus traversal evidence. No file was written into a personal destination. The separate export test used the application render path inside disposable data.

Corrected shared geometry reuse and dialog button proportions, then the compact volume overlap, then short-window text visibility and a default blue progress fill. At 734 x 651 with playback visible, Generate remains available above the player. At 624 x 451 the action measured 175 x 43 DIP and the file actions move into the drawer. The six requested outer sizes produced clients of 1264 x 711, 1350 x 759, 1584 x 891, 1904 x 1071 and twice 1924 x 1091. The host capped both large requests. All 30 resized probes kept the outer extent within the viewport. This is a width check only.

The desktop reported 100 percent and contrast off. Dividing window dimensions by 1.25, 1.5, 1.75 or 2 does not exercise Windows scaling. Real scaled monitors, QHD, 4K, large text, reduced motion, contrast palettes, Narrator, physical key order, a live Bengali IME, microphone capture, real cancellation races, picker completion and regional speech remain unverified. Bengali and mixed text came from the harness. No Bengali input method was configured. No machine settings changed.

### Timings and working set

| Process-relative measurement | English profile | Empty model folder |
|---|---:|---:|
| App initialization marker | 1340 ms | 1417 ms |
| Root loaded | 2203 ms | 2330 ms |
| First visible render callback | 2213 ms | 2339 ms |
| Workspace ready render callback | 3771 ms | 3943 ms |
| Engine health interval | 3709–5488 ms | 3884–5513 ms |
| Engine initialization duration | 1779 ms | 1629 ms |
| Healthy review entry | 5706 ms | 5748 ms |
| Desktop working set after short idle | 197.4 MiB | 201.1 MiB |

The workspace can render while health and hardware checks proceed. Render callbacks are proxies for visibility and readiness. They exclude physical scan-out and input latency. Full readiness remains close to V3. An independent fresh Python invocation measured 1106 ms for local English Studio.load after imports. The 33 nonzero synchronous route and layout measurements ranged from 23.8 to 150.8 ms with median 62.1 ms. Desktop samples measured 267.6 MiB during generation and 393.0 MiB in a maximized capture. The separate Python worker was sampled at 82.4 MiB before inference and up to 236.4 MiB after loading. The sampler labels the most recent completed capture. Working sets exclude some allocations and can miss brief peaks.

### Audit and recovery

NuGet transitive audit reported no vulnerable packages. The base Python pin audit confirmed Pillow 13.0.0 and CVE-2026-137940. The [maintainer advisory](https://github.com/python-pillow/Pillow/security/advisories/GHSA-rr9w-vmjp-9cg9) covers a crash in ImageMath integer division or modulo and lists 13.1.0 as patched. The configured index exposed only up to 13.0.0 at review. Tracked Python contains no direct Pillow import or ImageMath call. Indirect exposure remains possible. Before distribution, validate availability of a compatible Windows wheel, review transitive constraints, refresh any affected pins and hashes together and rerun isolated and model-backed smoke checks separately. No dependencies changed.

Use the isolated publish procedure below for approved future checks. For the eight design examples set VJ_LAB_EXAMPLES=1 in addition to VJ_PILOT_REVIEW=1 only in a separate model-free preview. Ordinary builds exclude the test paths. Do not apply these variables to a personal profile.

## Archived V3 evidence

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
