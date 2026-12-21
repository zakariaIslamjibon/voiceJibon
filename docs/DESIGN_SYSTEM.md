# Desktop design system

See [current design tokens](design/DESIGN_TOKENS.md) and [design QA](design/DESIGN_QA_REPORT.md). The app uses native WinUI controls and [Design.xaml](../src/VoiceJibon.Desktop/Design.xaml) for semantic surfaces, text and shared styles. Use the system font with Segoe UI fallbacks. Keep one primary action per editing context. Use the waveform for navigation and identity. The generation result stays reachable from the player.

| Role | Light | Dark |
|---|---|---|
| Paper | #FFFFFF | #141414 |
| Rail | #F7F7F8 | #1C1C1C |
| Ink | #171717 | #FAFAFA |
| Hint | #616166 | #B4B4BA |
| Line | #E4E4E6 | #353537 |
| Active | #E4EFF8 | #20354A |

Panel corners use 8 device-independent pixels, padding 18 and a one-pixel border. The primary button uses an 8-pixel radius, semibold text and horizontal/vertical padding of 19/11. Prefer native focus and pointer feedback. Avoid decorative elevation. Reserve dialogs for short decisions. High contrast has a system color dictionary and needs testing with user palettes.

For new controls favor 12–14 for supporting text, 14–16 for body copy and 24–32 for titles. Prefer a 4-pixel spacing grid, 16 or 20 pixel icons, native motion and no delay on critical feedback. Collapse navigation before compressing the editor. Some page-specific sizes remain inline. Consolidating type, spacing, icons, motion and breakpoint resources is pending.
