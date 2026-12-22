# Desktop design system

The pilot uses [Design.xaml](../src/VoiceJibon.Desktop/Design.xaml) for semantic brushes, component styles, spacing, type and the draft illustration. [Direction D](design/SIGNATURE_REVIEW.md) is the visual reference. See [measured outcomes](VALIDATION_REPORT.md).

| Role | Light | Dark |
|---|---|---|
| Paper | #FAFAFA | #101113 |
| Surface | #FFFFFF | #1C1D20 |
| Rail | #F3F4F5 | #161719 |
| Ink | #17181A | #FAFAFA |
| Hint | #62666D | #A5A9B0 |
| Line | #E4E5E7 | #2D3035 |
| Active | #FFFFFF | #222326 |
| Accent and selected text | #0F766E | #5EEAD4 |

Use Segoe UI Variable with Segoe UI and Nirmala UI fallback. The script is 22 effective pixels. Primary headings are 28. Below 1150 effective pixels the rail narrows from 218 to 68. The inspector needs 846 usable width and 560 client height. The compact expander retains the same live controls.

Panel corners use 8 device-independent pixels, padding 18 and a one-pixel border. The primary button uses an 8-pixel radius, semibold text and horizontal/vertical padding of 19/11. Prefer native focus and pointer feedback. Avoid decorative elevation. Reserve dialogs for short decisions. High contrast has a system color dictionary and needs testing with user palettes.

For new controls favor 12–14 for supporting text, 14–16 for body copy and 24–32 for titles. Prefer a 4-pixel spacing grid, 16 or 20 pixel icons, native motion and no delay on critical feedback. Collapse navigation before compressing the editor. Some page-specific sizes remain inline. Consolidating type, spacing, icons, motion and breakpoint resources is pending.
