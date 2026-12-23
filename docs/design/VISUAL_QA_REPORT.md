# Signature visual QA · round 02

The [native pilot report](../VALIDATION_REPORT.md) supersedes this archived concept review for application evidence.

**Design evidence only.** The local [review](SIGNATURE_REVIEW.md) contains 90 proposal views and 96 pages. There is no new native screenshot, product approval, usability score, release or inference claim. [SHA-256 manifest](SIGNATURE_CHECKSUMS.md) · [view inventory](SCREEN_INVENTORY.md)

| Check | Result | Limit |
|---|---|---|
| Render pass | Inspected the layouts in ten sheets and opened selected larger samples including Home, speech, regional, voice library, book, Studio and compact views | Static composition only |
| Correction pass | Fixed Bengali shaping using the installed Nirmala UI font and proper script shaping, widened filters, moved the About action away from window controls, corrected menu links and separated caption export from audio export | Glyph rendering in a native editor still requires testing |
| Geometry | All 90 local design sources parsed. Checked text bounds using font advances and overlapping baseline regions, plus navigation target bounds | Does not prove glyph clipping, translated fields, focus order, occlusion or live resize |
| Output | 87 PNGs at 2880 × 1800 and one each at 2304 × 1656, 2304 × 1296 and 3840 × 2160. All 90 decoded RGB images matched their respective PDF page images exactly | PDF uses fixed appearance. The screen text is rasterized |
| Navigation | 96 bookmarks and 3,181 internal link annotations. Validated target pages and bounds, both 45-entry indexes and all 2,606 in-screen links against the prototype mapping | Only linked destinations respond. The prototype cannot type, seek, play, save, train, generate or change a device |
| PDF inspection | Rendered and inspected cover, first index, generated-audio page and design comparison with Poppler. Unused font-name warnings appeared in the renderer | No replacement symbols seen in inspected report text. Narrator and tagged PDF conformance remain unverified |
| Accessibility | See [measured theme pairs and limitations](ACCESSIBILITY.md). View 81 is an illustrative contrast state | No real Windows contrast theme, IME or Narrator verification for Signature |
| Responsive | [25 layout calculations](SIGNATURE_LAYOUT_STUDIES.csv) give 7 focused, 7 compact and 11 expanded cases. Separate 640 × 360, 960 × 690 and 1920 × 1080 compositions show possible reflow | Upper bounds before taskbar and chrome. The smallest case needs a scrolling fallback if actual height falls further |
| Product evidence | The same two prior synthetic speech sources supply audio envelopes. 32 design-index references now point to Signature studies. All workflow evidence remains separate | No newly installed pack, enrollment, media asset or real task implied |

## Gaps before acceptance

The start, model and project examples represent distinct hypothetical sessions. Status, history, permissions and references must come from live state in production. There is no live sound, speaker evaluation, full project recovery, training session, detector, video render or general batch execution in these previews. The reviewed public guides do not cover every authenticated control. Compare all approved destinations against the historical captures in a disposable Windows profile. Apply the matrix below and extend it to the new states.

## Round 01 · earlier direction selection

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
