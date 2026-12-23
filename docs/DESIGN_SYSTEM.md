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

Use Segoe UI Variable with Segoe UI and Nirmala UI fallback. The editor uses 21 DIP for English and 23 DIP with Nirmala UI first for Bengali or mixed scripts. The shared title token is 27 DIP. The icon token is 17 DIP. Below 1150 effective pixels the rail narrows from 218 to 68. The inspector needs 846 usable width and 560 client height. The compact expander retains the same live controls.

Panel corners use 8 device-independent pixels, padding 18 and a one-pixel border. The primary button uses an 8-pixel radius, semibold text and horizontal/vertical padding of 19/11. Prefer native focus and pointer feedback. Avoid decorative elevation. Reserve dialogs for short decisions. High contrast has a system color dictionary and needs testing with user palettes.

## Phase 3.5 decisions

Use 12 DIP between fields, 16 between columns and 20 between sections. Use 36 by 24 desktop margins and 16 DIP on compact screens with 24 below. Use semantic theme brushes for selection, slider fill, progress, active navigation and focus. Use native caption behavior. The map uses #CDE8E3 and #9AD3C8 in light mode and keeps a list alternative. Preserve system color bindings on contrast themes. Validate those themes on real Windows before any conformance claim.

The editor action row stays above playback. Below 520 DIP high, move script actions into the inspector drawer. Keep the selected audio name apart from the script title. Measure peaks from the selected audio, retain a separate seek slider and let the user expand the short player. Use one session selection and one audio output. Keep file identifiers in the technical disclosure. Pair the visible voice name with actual installation and sample availability.

Public [speech workflow documentation](https://elevenlabs.io/docs/eleven-creative/playground/text-to-speech) informed the review of the path from writing to voice choice and generation. Signature uses an independent Windows rail, docked generation action, editable local draft and explicit pack selection. Return to the original route after dismissing dialogs. Match scripts by default during take comparison.

## Voice Lab boundaries

The recording workspace exposes a device selector, local consent, peak trace, clipping warnings, elapsed recorded time, pause and stop. Cancel the save prompt to discard an attempt and record again. My recordings provides playback through the shared player. Keep user recordings private. Review-only examples show missing hardware, permission, noise, clipping, insufficient audio, interrupted or active training and held-out evaluation. The examples are read-only and excluded from normal builds. Never report a noise classifier, training session or evaluation result from these views.

## Approved V4 foundation and Phase 4A

Reuse the neutral surfaces, high-contrast primary action, restrained teal selection, native typography and collapsible shell for all ten destinations. Use one shared player and the same elapsed and duration clock. Preserve a selected audio source independently of subsequent edits. Return focus to the invoking control after dismissal. Allow rows to wrap or scroll vertically in narrow windows. Show status in words as well as color.

Public [voice library guidance](https://elevenlabs.io/docs/eleven-creative/voices/voice-library) and the speech workflow above informed filter and retrieval goals. Signature uses local availability, explicit pack terms, a separate history view and one Windows export path. Compare [V5 evidence](WINDOWS_VALIDATION.md) with the V4 measurements.

## Phase 4B · Discover and reuse

V5 remains the approved baseline. Use a searchable list for tool discovery, a preview next to script templates and a common list or grid for projects and audio. Keep one primary creation or import command. Reserve row menus for infrequent actions. Preserve the command palette and prior session brief tools. Use the shared LibrarySearch style and the SearchMinWidth and TemplatePreviewWidth resources. On narrow screens fold secondary filters and stack actions below metadata. Identify selected takes with words and keep the shared player attached to the same source.

The public [ElevenCreative Studio workflow](https://elevenlabs.io/docs/eleven-creative/products/studio) informed the goals of starting with an example, changing a script and reusing local media. Signature makes a separate editable script before a template can affect the writing surface. The Windows asset row exposes usage and the player's existing export path. No external UI, content, API or asset was imported.
