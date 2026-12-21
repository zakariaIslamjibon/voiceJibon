# Signature component catalog

Use a common native command registry and the [round 02 resources](DESIGN_SYSTEM.md). The numbers identify local concept views. All families inherit [state and recovery contracts](SIGNATURE_INTERACTIONS.md). Compact icon commands need automation names and independent hit targets. Use named inspector sections and one selection owner per pane.

| Reusable family | Review views | Critical interaction |
|---|---|---|
| Title, breadcrumb context, rail, command palette, menus | 01, 55–57, 82–86, 90 | Label opens default, chevron reveals group, preserve focus on dismissal |
| Primary, secondary and icon commands | 04, 51, 73 | One dominant task action, destructive confirmation defaults to safety |
| Text editor, tabs, slider, dropdown and toggle | 04, 43, 47–48, 64 | Keyboard precision, script-specific shaping, supported settings only |
| Search, filters, tool entry and status | 02, 05, 65 | Place availability and next action with their item. Do not infer identity attributes |
| Voice, project, recipe and media rows | 03, 05–06, 33–36 | Distinguish preview from selection and commitment |
| Player, waveform, monitor, ruler and mixer | 18, 22–23, 52, 68, 71 | One selected take, one timebase per source, idle meters and labeled transport |
| Outline, property inspector and node editor | 20, 30, 69–70 | Selection-specific actions, typed connections and ordered alternative |
| Progress, notification, error, empty state and dialogs | 38, 46, 49–51, 57–58, 72–73 | State only from a real operation in production. Restore focus and retain recoverable input |

## Shared behavioral baseline from round 01

Bind these families to centralized theme resources and native control templates after approval. All actionable components require default, pointer-over, pressed, keyboard-focused, disabled with reason and busy states. Selectable items expose selected, checked or expanded state to automation. Validation persists until corrected. Use focus indicators independently of selection. Support pointer, keyboard and high contrast.

| Family | Contract and recovery |
|---|---|
| Command bar, split actions, contextual menu | One default action. Keep its label while running. Move secondary actions to named overflow. Support Shift+F10 and restore source focus on Escape. |
| Text, number, slider and choice fields | Visible labels, unit and allowed range. Permit keyboard precision, preserve Unicode, validate inline and restore prior value on cancel. Pair slider with readable value. |
| Search, filter, tabs and dropdown | Clear query separately from filters. Report match count, retain selection by stable key and show a reset action when empty. Arrow keys move within a group. |
| Directory entry and availability badge | Icon, name, short purpose, state, nearby entry action and separate favorite. Explain model setup, rights, planning and research. “Ready” applies only to the named local operation when validated. |
| Recipe and project | Decorative preview, inputs, outputs, effort and requirements. Start opens an editor with review. Warn before replacing a draft. Projects expose type, last real output and recovery. |
| Voice row and inspector | Play only a real sample. Selecting a row inspects it. Use applies it. Show model provenance, language, supported parameters, consent and restrictions before import, capture or use. |
| Tables, list and property grid | Virtualize large collections. Announce headers and selection. Preserve sort and keyboard anchor. Label the inspected entity. Show unavailable states for incompatible selections. |
| Audio, waveform and ruler | Play, stop, seek, volume, exact elapsed and duration. Expose keyboard time entry and accessible transport names. Identify source and project time separately. Display a decode error when peaks are missing. |
| Timeline, lanes and mixer | Select one clip, retain original media, offer numeric trim and gain alongside drag. Expose track controls and zoom, keep selected range visible. Audio only until a video pipeline exists. |
| Video monitor and node canvas | Future only. Require frame navigation and timecode for video. Graph editing needs typed ports and keyboard equivalents. Current flow plans allow ordered steps only. |
| Tasks, progress, notification and empty view | Announce important changes once. Provide Cancel only when possible. Retain last valid output, offer retry or locate. Empty views contain an actionable first step or explain the missing prerequisite. |
| Dialog, destructive action, file drop | Use native pickers, show validated proposed inputs before replacing work, default to safe dismissal and return focus. Avoid drag-only workflows. Never infer permission from a dropped file. |

## Existing native implementation at 07fab37

| Family | Implementation | Behavior and gaps |
|---|---|---|
| Rail and search | Destination, Current, ContentDialog, ListView | Compact tooltips, action aliases, Enter, filtered empty text. No command history |
| Commands | Command, Action, ActionPanel | Native keyboard activation and wrapping rows. No custom split button |
| Editors | Notes, Choice, NumberBox, Slider, Expander, CheckBox | Session notes and model-aware options. Existing script has separate local autosave |
| Status | InfoBar, job strip, ProgressBar, PlanningNotice | Engine events only, cancellation and explicit planning limits |
| Data | Entry, Pair, Card, Projects | Type and title filtering, 20 visible entries per batch. Full metadata still queried |
| Media | Player, Studio, Timeline | Native transport, real waveform, cue navigation, audio lanes. No video player or video track control |
| Planning | FlowNode, zoomable ScrollViewer, compatible step selector | Ordered typed steps, undo last. Free node placement, branching, graph import and execution pending |
| Destructive actions | Confirm, native file pickers | Review local deletion or replacement first. No project recycle bin |

Future property inspectors, video comparison, data tables and graph ports need interaction prototypes and assistive testing. Use native controls for tabs, radio choices, menus and drag targets where meaningful. Avoid active controls that cannot produce their advertised result.
