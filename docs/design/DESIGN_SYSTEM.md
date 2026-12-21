# River · proposed Windows design system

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
