# Visual review · direction selection

## Evidence checked

* Baseline only — 78 local XAML viewports across 26 routes. The capture ledger has 26 Light and 26 Dark at 1144 × 761, plus 26 Default at 674 × 621, all scale 1. Default resolved to light. See [baseline test evidence](DESIGN_QA_REPORT.md) and [review pairs](BEFORE_AFTER_REVIEW.md).
* Concepts — inspected 16 full desktop proposals at 1440 × 900 and one compact composition at 920 × 660. Checked XML parsing, unique clip references, text origins within the view box and absence of external links. This cannot detect every glyph collision. Corrected the dark inspector note, dark transport symbol, manuscript word count and script caret. The PDF comparison and 17 detail pages use local renders. Page labels and 26 internal links were checked.
* The sample full and short takes use 98,306 and 42,625 samples at 22,050 Hz from previous isolated synthetic speech checks. Display envelopes use peak bins. The artwork on template cards is illustrative. Book copy and project names are illustrative drafts. A proposed two-clip arrangement places the second source at 4.6 s. There is no rendered mix, trained regional voice, generated chapter or user recording in this review.
* Local pack availability depicts the earlier isolated Piper LJ Speech and Whisper Tiny fixture. No inference, new app test or model assessment was run for the concepts. Live behavior must query actual readiness, terms and permissions. The 489 workflow records retain their previous evidence.
* Calculated relative luminance ratios for River body, secondary and accent against white are 15.42, 6.13 and 6.16 to 1. Selected teal on pale mint is 5.27 to 1. Dark foreground and secondary on panel are 12.04 and 8.01 to 1. Dark button foreground on mint is 10.25 to 1. These sample checks exclude interaction states, custom drawing and Windows contrast overrides.

## Windows matrix pending approval

Cells show floored physical size divided by display scale. These are upper bounds in effective pixels before window chrome, work area and taskbar deductions. All 25 actual combinations remain untested for the proposed UI.

| Display | 100% | 125% | 150% | 175% | 200% |
|---|---|---|---|---|---|
| 1280 × 720 | 1280 × 720 | 1024 × 576 | 853 × 480 | 731 × 411 | 640 × 360 |
| 1366 × 768 | 1366 × 768 | 1092 × 614 | 910 × 512 | 780 × 438 | 683 × 384 |
| 1920 × 1080 | 1920 × 1080 | 1536 × 864 | 1280 × 720 | 1097 × 617 | 960 × 540 |
| 2560 × 1440 | 2560 × 1440 | 2048 × 1152 | 1706 × 960 | 1462 × 822 | 1280 × 720 |
| 3840 × 2160 | 3840 × 2160 | 3072 × 1728 | 2560 × 1440 | 2194 × 1234 | 1920 × 1080 |

After approval, measure the actual client at each setting. Test Light, Dark, System and contrast themes, enlarged text, mixed-DPI moves, narrow snapping, keyboard, Narrator and recovery in a dedicated profile. Check empty, populated, busy, stale, missing file, missing model, cancelled, denied and failed states. Include long multilingual scripts, a two-cue edit and restart. Confirm focus and source identity after each transition. Block acceptance for inaccessible commands, clipped data, misleading availability, destructive focus defaults, unreadable text or unreachable output. Capture every correction and retest before final review.
