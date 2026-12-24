# voiceJibon · Signature for Windows

Created by Zakaria Islam Jibon

Your Voice. Your Freedom.

## Owner review · 24 December 2026

The [correction record](WINDOWS_POLISH.md) covers 20 problems addressed in f6e55e7, with measurements from the previous and current previews. The private delivery includes 267 native screenshots and 262 comparisons.

The signed-off visual direction is D. The Windows implementation is ready for the owner's visual decision. Functional expansion and new model work remain on hold. The native application is written in C# and WinUI 3. Interface text is English. Scripts, chapter names, subtitles, speaker labels and other user content retain their original language.

The [view matrix](../FEATURE_MATRIX.md) identifies each of the 45 primary destinations and 45 supporting states. The [functional ledger](../FEATURE_PARITY_MATRIX.md) uses a different numbering scheme. Adding a screen does not establish an inference, quality or accessibility result.

## Open the local build

Run `output/ui-final/Windows/voiceJibonPreview.exe` in the checkout. Keep the Windows folder and repository together. The x64 development app uses the existing machine environment, Windows runtime and local Python worker. Its library lives in `Windows/preview-data/voiceJibon`. The regular app profile is separate. This build contains no automated review entry point. The local preview uses the existing hash-checked Tiny Swara pack by Xeven7 under Apache-2.0 with AI4Bharat Rasa data credited under CC BY 4.0. Consult the repository notices and model terms before reuse. There is no account requirement. Do not distribute this local folder.

Start in Home or press Ctrl+K for a named tool. Try Create speech with Bengali text and Tiny Swara, compare readings, then open Audio Studio. Choose Timeline for a multitrack mix. For Video Studio choose a permitted local file. Its monitor plays the original. The persistent player auditions the selected replacement. Review permissions before export. Press F11 to toggle full screen. Help lists the context-sensitive editing shortcuts.

## Audit and design decisions

The previous inventory had 34 primary and 39 supporting native entries. General briefs shared several unrelated tasks. Long forms obscured time relationships, the video view emphasized export, and smaller windows had limited space for actions. The initial inventory also understated the existing linear audio work in the working tree. That work was retained in b3e6621. The integrated UI and its native review checks are in 96ed22f.

| Area | Windows implementation | Limits |
|---|---|---|
| Home, search, projects | Empty and returning states, grouped rail, recent work, quickstarts, favorites, tool list or grid, notifications, search and collection filtering | One collection label per entry. No nested folders or collaboration |
| Speech and discovery | Editing with selection-aware commands, language guidance, voice inspector, history, comparison, selected take and export. Map and list share a district across eight divisions and 64 districts | Geography does not establish language variety. No qualified regional pack |
| Voice design, remixing and isolation | Guided direction, local reading handoff, delivery controls, comparisons, source inspection and existing cleanup tools | No custom timbre model, learned remix or stem separation |
| Lab and training | Guided and advanced routes to practice, rights, review, configuration, versions and evaluation | No new recording or training in this pass. Unsupported metrics stay unavailable |
| Audio and timeline | Waveform, range, playhead, ruler, zoom, draggable trim, move and fade handles, lock, snapping, numeric edits, gain, split and recovery | Output is a new local recording. Pointer hardware and assistive use need broader checks |
| Video | Windows monitor, size selector, seekable timing map, audio waveform, optional bilingual lanes, source selection, permission and export | First picture stream with one replacement mix. Overview caps at 500 cues per selected track. No multilayer video cutting or composite preview |
| Transcript, subtitles, dubbing | Timed navigation, text search, separate cue timing and dialogue inspectors, original and translated versions, optional picture context | Translation quality remains limited. The timed test captions were supplied fixtures |
| Books and podcasts | Separate manuscript and scripted turn editors with contents, cast, voice assignment and existing render commands | No automatic writing or cast inference |
| Creative media | Music, image, video, avatar and lip timing workspaces have separate inputs, reference handling, timing or dimensions, settings, versions and JSON briefs | Session planning and local media inspection. No new generation engines. Brief exports exclude attached files and paths |
| Flows | Compatible audio ports, ordering, zoom, pan, move together, presets, source checks, cancel, replay and render through a chosen effect. The sequence planner is preserved | One ordered chain of up to eight effects. A partial render starts from the source. No cache or branch execution |
| Producer and agents | Manual outline, checklist, draft agent library, configuration, knowledge reference and rehearsal | No autonomous tools, retrieval, live conversations or external integrations. Save useful drafts explicitly |
| System | Local pack terms, tasks, API, integrations, usage, workspace, settings, first run, Help and About retain the same shell | No new hosted service, administrative role system or release |

## Component conventions

Use the semantic resources in `Design.xaml` and the native helpers in `SignatureControls.cs`, `SignatureShell.cs`, `Workspace.cs` and `MonitorDesk.cs`. Use WinUI keyboard focus, disabled, pressed, hover and high contrast resources. Headings, advisory bands, status messages, context menus, searchable lists, dialogs, control groups and inspectors share existing control behaviors. Waveforms, clips and ports use custom drawing with standard keyboard controls alongside them.

- Paper, surface and rail stay distinct. Ink, hint, accent, warning and blocked text have separate theme keys. Teal marks selection and time. A label or shape also communicates state.
- The type stack is Segoe UI Variable, Segoe UI and Nirmala UI. Text sizes include 27, 18, 16, 14 and 13 effective pixels. Spacing uses 4, 8, 12, 16, 20, 24 and 32.
- The navigation rail changes from 218 to 68 effective pixels. Below 760 available pixels editors stack the inspector under the content. In wide layouts use the inspector arrow to hide or show it. Drag the divider or use Left and Right. Numeric tools remain available.
- Keep typing and IME composition local to the active field. Avoid global editing commands while a modal is visible. Restore the invoking control when it still exists. Repeated navigation must preserve in-progress text. Keep view motion short and honor the Windows animation setting.

## Public interaction research

The [Studio documentation](https://elevenlabs.io/docs/eleven-creative/products/studio) describes working with assets and tracks. The design decision here was to expose timing in the editor and keep local playback accessible while scrolling. The [Voice Library guide](https://elevenlabs.io/docs/eleven-creative/voices/voice-library/) describes voice discovery and filtering. Our separate Bangladesh district and variety selectors prevent a map choice from implying a playable model.

The [speech guide](https://elevenlabs.io/docs/eleven-creative/playground/text-to-speech) describes selection and generation settings. The Windows implementation keeps one selected recording for playback and export. The [Flows guide](https://elevenlabs.io/docs/eleven-creative/products/flows) describes node connections and reruns. The Windows canvas exposes only validated audio operations that the existing engine can execute. See [earlier research](SIGNATURE_RESEARCH.md). These are publicly documented patterns. No account-only UI, exact interaction timing, private service, supplier artwork or user-provided competitor screenshot was used.

## Native evidence index

Under `output/ui-final/Screenshots`, Light, Dark and Compact each contain 45 primary captures, 14 extra destinations and a tool grid. Extra file numbers 46–59 follow capture order only. The supporting IDs below use the historical matrix numbers.

| Supporting IDs | Evidence in Screenshots |
|---|---|
| 46–52 | States covers empty, mixed, running, rejected and generated. Speech 04 and Support cover Bengali and missing packs |
| 53–59 | States first visit and empty projects, Support no packs and search, Compact 04, Extra Notifications and Help, Dialogs export |
| 60–67 | Dark 11, 01 and 04, Dialogs pronunciation, Support advanced, ToolGrid, States documentary and Voice versions |
| 68–75 | Timeline and Editors, Voice dialogue and cast, Support ordered steps, Dialogs compare, model terms and keep running, Compact and Light 04 |
| 76–81 | Support translation and batch, Extra speech detection, embedded audio and display, Editors Studio. Contrast status was off |
| 82–90 | Support contains the five rail menus, project menu, training and caption export. Dialogs compare and export show the selected short take |

See [Windows verification](../WINDOWS_VALIDATION.md) for the test boundaries. The local Validation folder contains CSV dimensions, per-run checks, build logs and screenshot hashes. Images are native rendered surfaces. Menu crops may have transparent backgrounds. The moving color chart is synthetic test footage. Do not publish captures or payloads from development profiles.
