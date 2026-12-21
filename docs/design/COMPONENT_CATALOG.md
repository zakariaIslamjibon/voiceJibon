# Native components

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
