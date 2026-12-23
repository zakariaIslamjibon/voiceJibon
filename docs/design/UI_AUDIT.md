# Rejected desktop experience · 07fab37

Owner review rejected the visual design. Retain functional paths, storage, tests and history. No route passes the new design gate by inheritance.

The audit uses the previous isolated native sweep of 26 destinations in three conditions, the populated speech, flow and caption checks and the current source. The new attachment contains the directive only. There were no additional reference screenshots. Private captures remain under the ignored review directory described in [Before and after](BEFORE_AFTER_REVIEW.md).

## Shared defects

MainWindow.xaml assigns every destination a vertical stack with a 1024 DIP maximum, identical heading and scrolling parent. At 1920 effective pixels the 224 rail and two 36 margins leave 1624. That cap removes 600 from the available working width. At 2560 it removes 1240. These are derived limits. Only the smaller viewports have actually been captured. The repeated top breadcrumb, duplicate heading and remote All tools command use space without explaining the next action. The playback strip reduces the scroll area even when the user needs the bottom commands.

Workspace.Pair puts the second item at the far edge of a stretch column. In the 1144-wide All tools capture the first description starts at x≈260 and its Home button at x≈1000. The first description ends near x≈495. A user has to cross about 500 pixels of blank area. Several functions share a pencil icon. Group labels, route names and status recur without a clear hierarchy. Small windows lose rail text. The engine dot alone cannot explain availability. Tool search, side rail and directory each expose different groupings. The UI Automation focus report and visible caret sometimes disagreed. Recheck actual focus with Narrator.

## Per-destination findings

| Baseline destination | Observed problem or source risk | Required change |
|---|---|---|
| Home | Setup competes with narration, repeat import and no meaningful return path to an edit | One resume area, concise start commands, project history, contextual pack state |
| Projects | Repeated framed rows and metadata scan poorly | Selectable library rows grouped by type, filters and nearby item actions |
| Quickstarts | A single dropdown hides options and prerequisites | Illustrated searchable recipes with expected result and requirements |
| Create speech | Settings precede text, action competes with transport | Script first, side inspector, persistent render action, take comparison |
| My voices | Capture instructions dominate browsing, training below entries | Separate discovery, consent, profile and training contexts |
| Regional voices | Eight divisions reduce to a dropdown and notes | Distinct research view with geographic scope, readiness and review stages |
| Studio | Empty import commands or vertical effect stack | Selected clip, timeline, tools and contextual properties together |
| Timeline | No shared space for source, waveform and arrangement | Integrate with Studio and allow individual panes to collapse |
| Audiobooks | Long stack of chapter forms, no overview | Outline, one manuscript and per-chapter casting |
| Tools | Transcription and unrelated recording cards compete | Direct task entries for capture, recognition, repair and conversion |
| AI models | Uniform install cards obscure local state and restrictions | Separate installed and optional packs, terms next to setup |
| Settings | Hardware, privacy, text rules and updates share one scroll | Section index and bounded rows with local controls |
| All tools | Remote action buttons, duplicate navigation and little availability information | Whole selectable entries and status filters |
| Flows | Long ordered strip lacks graph navigation | Typed keyboard sequence first, graph overview only after design verification |
| Caption review | Nested scrolling, timing header repeats, actions below cues | Shared ruler, cue grid and one selected cue inspector |
| Integrations | Instructions occupy the role of a console | Read-only local connection facts and scoped documentation |
| Sound effects | Few distinctions between brief and generator | Cue sheet with loop notes and explicit planning state |
| Music | No relationship between form and arrangement | Section outline, lyric draft, arrangement notes |
| Images | Technical controls appear before source context | Reference brief, composition and output specification |
| Video | Opening and closing frames resemble ordinary text fields | Shot sequence and shot detail |
| Avatar and sync | Identity warning can be separated from notes | Eligibility before cast detail, no capture |
| Voice design | Text areas resemble an active voice creator | Original voice brief, sample wording, unavailable audition |
| Producer | A list of instructions appears as an unstructured note | Editable production plan with manual review |
| Conversation | No separation between an exercise and a live agent | Scenario, turn outline and safety constraints |
| Embedded audio | Short metadata form without package boundaries | Metadata and delivery requirements, no publish command |
| Speech detection | Question form implies an analysis path | Evaluation notes and explicit absence of a detector |

This is a source and viewport audit. Populated variants, all dialogs, error recovery, large libraries, high contrast and scaled Windows sessions need further observation. The full defect count is unknown.
