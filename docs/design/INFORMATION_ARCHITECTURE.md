# Proposed task navigation

The local workspace is the scope for project names, files, permissions and job history. Never imply account sync. The title strip contains pane toggle, context trail, command search, Tasks, notifications and native caption buttons. The page header identifies the current document or task and the primary action. Use a native drag area outside interactive controls. Preserve back navigation, selection and unsaved edits.

| Surface | Entries | Why |
|---|---|---|
| Workspace | Home, All tools, Projects, Quickstarts | Resume a real draft, find a task, browse local assets or start from an example |
| Create | Text to speech, Voice library, Audiobooks, Studio, Captions | Frequently repeated editing and audition work |
| Development | Regional voices, AI models | Inspect study readiness, terms and device support separately from generation |
| Footer | Help, Settings, local engine state | Recovery and configuration remain available during work |
| All tools | Speech and voices, Audio intelligence, Music and sound, Images and video, Production, Automation, Model development, System | Scope by availability, favorites or recent use, then open an entry in context |

**Navigation contracts.** Ctrl+K searches actions, aliases and local projects. The same command conditions apply in search, overflow and context menus. Escape restores focus. Enter opens the selection. A context change never submits a job. Retain the previous folder, filter, scroll position and caret. Separate opening, preview, use and export. Model setup returns to the pending task after explicit review. Keep one optional player bound to a specific file. Studio owns playback while active. Closing a player leaves the file intact.

**Return and recovery.** Home prioritizes a resumable project, shortcuts and recent outputs. Let pins replace default shortcuts. A new workspace starts with Write, Import and setup guidance. Tasks exposes running and finished jobs with genuine progress or an indeterminate state, cancellation if supported, open result and retry after review. Notifications link to their source without exposing private text. Missing files offer Locate or remove reference. Keep edits when a pack or output folder is missing.

**Adaptive transitions.** Measure the usable WinUI Grid after chrome and user text scaling. At 1280 effective pixels and above prefer labels, working area and inspector. From 1040 use a compact rail and retain the inspector only if the editor keeps 520 DIP. Below 1040 open properties as a dismissible pane. Below 760 convert the rail to an overlay and put search in the command bar. Below 560 high collapse playback to a transport row and move takes to a tab. Preserve Generate, keyboard focus and scroll access at the smallest sizes. Use a single scroll owner per pane. Allow horizontal movement within a timeline or graph. Preserve the active clip, time and zoom during resize and monitor changes.

## Earlier grouping at 07fab37

Keep frequent destinations in the rail. Group starting points and files under Workspace, spoken content under Speech, and editing under Production. Keep setup and preferences at the foot. Move less frequent tools into a searchable directory. Use Ctrl+K for direct names, task aliases and local titles. This avoids a rail entry for every model and retains existing page names.

A single long tool list makes editing routes harder to reach at compact sizes. A separate directory costs one extra selection, offset by search. Validate first-use discovery, time to first clip and return to the last draft in owner review. No user study has been completed.
