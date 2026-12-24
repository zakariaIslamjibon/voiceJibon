# Signature D · Windows corrections

24 December 2026 · Native source f6e55e7 · Awaiting owner visual approval

The pre-change pilot at 79abef6 and the integrated base at 66ccf8a had the same desktop source. The review covered the [45 workspaces and 45 supporting entries](../FEATURE_MATRIX.md), including menus, dialogs and states. The baseline contained 262 matching PNGs and 180 resize observations. The new run covers the same views plus five stress captures. Open `output/ui-final/Comparisons/README.md` locally for the 262 pairs. Captures show test profiles. Playback positions, focus and timestamps can differ.

## Findings and corrections

Twenty distinct problems were addressed. A shared defect counts once even if it affected several workspaces. The first item was a data-loss risk found in code. The regression checks exercise the corrected paths. A passing sample does not establish coverage of every input method or physical device.

| ID | Priority | Observed problem or risk | Change and inspection point |
|---|---|---|---|
| 01 | P0 | A page switch could flush captions, book or podcast text before the deferred change event | Capture changes synchronously. The editor run checks the last edit immediately after leaving and reopening all three |
| 02 | P1 | Starting audio could leave picture playback running | Coordinate the preview players in both directions. Video checks verify focus of playback and the export target |
| 03 | P1 | Folding the player removed seeking and the arrow could contradict the current state | Keep the time slider and use the effective folded state. See Compact 04 and Polish Minimum |
| 04 | P1 | Bengali writing with an English voice stalled even with a compatible local pack | Offer a specific installed choice without overwriting the script or private profile. See Polish MatchingVoice |
| 05 | P1 | The shortest rail lost direct editor access and a partially visible icon competed for space | Use two short layouts, an overflow menu and a minimum of 640 by 360 logical units. See Compact 04 and Polish Minimum |
| 06 | P1 | Enter could dispatch a search during input composition. The count split combining sequences | Guard composition in search and count text elements in speech. Physical Bengali IME testing is outstanding |
| 07 | P1 | The last ruler time could crowd its neighbor and blank waveform areas missed pointer input | Reserve end-label width and give the editing surface a hit target. See Editors and Timeline. Physical dragging needs more coverage |
| 08 | P2 | Nested destinations lost their active navigation cue | Mark the current section with a line and the open submenu item with a check |
| 09 | P2 | Home repeated start actions and spent space on decoration | Separate resume, new script, audio import and recent voice playback. See Home and State FirstVisit |
| 10 | P2 | The speech inspector repeated names and pushed controls below the fold | Put language and voice first, shorten labels, enlarge writing space and identify the voice in compact mode |
| 11 | P2 | The regional map displaced details on short screens and availability messages were ambiguous | Size the map to the viewport, retain district selection in the list and distinguish research, unverified and unavailable entries |
| 12 | P2 | Dense voice rows obscured preview requirements | Group creation commands, explain missing readings and retain license details and noncommercial restrictions |
| 13 | P2 | Search exposed duplicate aliases and mixed system tools into developer tasks | Group by purpose, resolve equivalent destinations and prefer direct matches |
| 14 | P2 | Appearance changes rebuilt the settings page and disturbed its position | Apply theme in place. Group general, speech and audio, and system controls |
| 15 | P2 | Pack rows occupied extra height and first-run actions had ambiguous accessible names | Tighten model rows and include the pack name on each setup action |
| 16 | P2 | Old notices persisted between tasks and common file failures exposed technical detail | Clear stale notices and provide recovery text for missing files and access failures |
| 17 | P2 | Library filters repeatedly queried favorite flags and long names disappeared too soon | Load favorite keys together, search fields separately and allow two title lines. See Polish Projects and Search |
| 18 | P2 | Mixed-height actions aligned unevenly when wrapping | Center each line of native actions and share control, spacing, focus and dialog resources |
| 19 | P3 | Creative brief actions competed with their status messages | Reduce emphasis on versions and explain session retention. Planning and rehearsal remain labeled |
| 20 | P3 | The unplayed waveform was faint and timeline keyboard cues were incomplete | Strengthen the waveform, label controls and include split and undo shortcuts in Help |

## Measurements

The same outer scroll measurement in logical units was compared using the two Final-controls files. Intentional list scrolling and inner text scrolling remain available.

| View and outer window | Previous | Current |
|---|---:|---:|
| Text to speech, dark, 1280 × 720 | 105 | 0 |
| Voice library, light, 1460 × 970 | 107 | 0 |
| Voice library, dark, 1280 × 720 | 357 | 142 |
| Voice library, compact, 640 × 490 | 907 | 587 |
| AI models, light, 1460 × 970 | 145 | 15 |

The [public interaction references](SIGNATURE_WINDOWS.md#public-interaction-research) informed the review of voice discovery, the speech inspector, track timing and edit history. Local model terms, the selected take, district discovery and offline processing remain specific to voiceJibon. No competitor assets were used.

Review the [test record and remaining limitations](../WINDOWS_VALIDATION.md) before proceeding. The [workflow ledger](../FEATURE_PARITY_MATRIX.md) remains at 17 verified local scopes out of 490. No new model training, distribution or feature phase is authorized by these results.
