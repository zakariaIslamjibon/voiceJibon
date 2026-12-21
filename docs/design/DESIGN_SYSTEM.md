# Signature · proposed Windows design system

Round 02 supersedes the color choices and layout defaults below. See [review](SIGNATURE_REVIEW.md), [architecture](INFORMATION_ARCHITECTURE.md) and [interaction contracts](SIGNATURE_INTERACTIONS.md). These specifications are for future WinUI 3 resources. Production XAML remains unchanged.

| Semantic resource | Light | Dark | Contrast role |
|---|---|---|---|
| Canvas | #FAFAFA | #101113 | Window |
| Navigation | #F3F4F5 | #161719 | Window |
| Surface | #FFFFFF | #1C1D20 | Window |
| SurfaceSecondary | #F7F7F8 | #222326 | ButtonFace |
| TextPrimary | #17181A | #F5F5F5 | WindowText |
| TextSecondary | #62666D | #A5A9B0 | WindowText |
| Divider | #E4E5E7 | #2D3035 | WindowText when essential |
| Action / label | #17181A / #FAFAFA | #F5F5F5 / #101113 | ButtonFace / ButtonText |
| Accent | #0F766E | #5EEAD4 | Highlight |
| Selection | #E5E7E9 | #2D3034 | Highlight with HighlightText |
| Warning / error | #8B5018 / #AC382C | #FFCD8E / #FFB9AD | Text with glyph |

Use a theme-aware dictionary shared across all workspaces. Match Windows for System mode. A forced contrast theme overrides local preference. Keep separators decorative. Use TextSecondary or a system control edge where a boundary is essential. Restrict accents to active elements, focus, status, audio and occasional application marks.

### Type and spacing

Use Segoe UI Variable with Segoe UI fallback in native controls. The stills use installed Segoe UI. Use Nirmala UI or Windows script fallback for Bengali, with line room for combining marks. Never map user text to English or replace stored Unicode with shaped outlines. The desktop shell stays in English.

| Style | Size / line DIP | Weight and use |
|---|---|---|
| Display | 32 / 42 | Semibold on first run |
| Page | 28 / 36 | Semibold, one page identity |
| Section | 20 / 28 | Semibold, pane headings |
| Component | 16 / 24 | Semibold, item name |
| Body | 15 / 22 | Regular, menu and controls |
| Secondary | 14 / 20 | Regular, explanation |
| Support | 13 / 18 | Semibold, status and accelerator |
| Script | 24 / 40 | Regular, editable text. Bengali study uses 28 with additional leading |
| Manuscript | 19 / 34 | Georgia for supported runs, system fallback for others |
| Time | 14 / 20 | Tabular digits, Consolas where appropriate |

Use 4, 8, 12, 16, 20, 24, 32, 40 and 48 DIP space resources. Inputs begin at 44 DIP, row targets at 40, primary actions at 40–50. Icons use 18–24 DIP with optical centering. Use 4 DIP small radii, 6–8 for fields and 8–10 for surfaces. Use flat separation and reserve native elevation for flyouts. Keep the monochrome waveform, split wordmark, creator attribution and tagline. No gradients or permanent metrics in creative editors.

## Archived River · round 01

Pending owner approval. These semantic names define the intended central WinUI resource dictionary. No native resource has been changed. Use ThemeResource for colors, shared styles for state transitions and system overrides for contrast. Keep the C# MVVM commands, Windows pickers and local processing boundaries.

| Resource role | Light | Dark | Windows contrast theme |
|---|---|---|---|
| Canvas / panel | #F4F6F5 / #FFFFFF | #131E1F / #202D2E | Window |
| Rail / selected rail | #162929 / #294B47 | #102021 / #294B47 | Window / Highlight |
| Body / secondary | #192728 / #536567 | #E2EFEB / #B5C6C3 | WindowText |
| Action / on action | #006E63 / #FFFFFF | #77DCC4 / #102021 | Highlight / HighlightText |
| Selected surface | #E0F1EC | #294E49 | Highlight |
| Separator / control edge | #DBE2E0 / #CBD5D2 | #374745 / #536866 | WindowText |
| Ready / needs attention | #006E63 / #89411F | #77DCC4 / #FFCA84 | Text and status glyph |
| Error / information | #A13528 / #335F99 | #FFB3A8 / #AACBFF | Text and status glyph |

Use a stronger secondary outline where the boundary alone identifies an input. Selection includes a marker and text. Errors name the affected item and the next action. Never depend on hue, animation, shadows or a waveform alone.

* Use Segoe UI Variable with Segoe UI fallback. Caption 12/16 regular, body 14/20 regular, action 14/20 semibold, section 18/24 semibold, title 30/36 semibold. Script 22/34 and manuscript Georgia 20/34 use Windows script fallback and user text scaling. Use Consolas 13/18 for time. Preserve user text, language runs and IME composition.
* Space steps in DIP are 4, 8, 12, 16, 20, 24 and 32. Use 4 for a compact field radius, 6 for buttons and 8 for grouped surfaces. Control heights start at 32 compact, 36 standard and 40 primary. Let content grow. Icons use 16, 20 and 24 with consistent strokes. Enlarge the hit area independently.
* Use a 56 title strip including native caption controls, 212 expanded rail or 60 compact and 16–32 outer margins. Bind columns to available client width. Default inspector 320–352 with a resize handle. Leave the timeline and editor flexible. Keep reading lines near 60–80 characters. Permit the settings detail to stop near 884. Avoid a global maximum on editing workspaces.
* Keep resting surfaces flat. Use native flyout and dialog elevation only. Focus uses a 2 DIP contrasting ring and visible 2 DIP separation. Pointer changes take up to 80 ms, pane transitions 160 ms. Respect reduced motion and native contrast overrides. Don't animate meters without measured values.
* Retain the monochrome waveform and voice**Jibon** lockup. Use the mark alone where space is limited. Installer and About include “Your Voice. Your Freedom.” and “Zakaria Islam Jibon”. Keep the splash static and the icon legible in monochrome. Use the original river artwork on return and discovery views only. Treat decorative artwork as silent in UI Automation.

## Rejected baseline resources for migration

[Design.xaml](../../src/VoiceJibon.Desktop/Design.xaml) supplies theme brushes, buttons, selected navigation, typography, surfaces and workflow templates. Keep native window chrome, the monochrome waveform and the voice**Jibon** wordmark. Use English UI copy and allow multilingual content. Prefer one clear action per task. Use a small amount of blue for selection and planning information. Keep media previews grounded in real data. [Tokens](DESIGN_TOKENS.md) and [component behavior](COMPONENT_CATALOG.md) describe the current scope.
