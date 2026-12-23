# Signature interaction specification

The linked PDF is a navigation prototype. Its internal destinations demonstrate selected paths. All editing, inference, confirmation and device actions are visual states. No PDF interaction performs an operation on the machine.

| State or event | Expected native response | Recovery and test |
|---|---|---|
| Pointer hover | Use a subtle secondary fill and a delayed text tooltip for unfamiliar controls. No movement or autoplay. | Leave returns to rest without committing a selection. |
| Press, selection, focus | Press changes fill briefly. A persistent marker plus label denotes selection. Show a separated two-DIP keyboard ring even on selected rows. | Preserve the selection while focus moves into its inspector. |
| Disabled | Retain a readable explanation beside unavailable output. Offer setup, review terms or a supported alternative when relevant. | Apply identical eligibility in search, context menu, buttons and shortcuts. |
| Empty | Show the first permitted action and its prerequisite. Never preload a fictitious project into a real first session. | Opening a starter checks for existing unsaved edits. |
| Loading | Keep current text editable and bind the task to its original draft version. Announce the activity once. | Only show measured progress. For indeterminate work, expose status and supported cancellation. |
| Success | Link to a saved output only after verification. Keep previous takes and select one player. | If text changed during generation, identify the earlier version. |
| Failure | Show the failed operation and one recovery action beside the preserved input. Link the notification to that scope. | Retry with a reviewed destination. Keep the previous successful file on failure. |
| Cancellation | Name the job and consequence. Prefer Keep running in the confirmation. Await acknowledgment. | If completion wins the race, show the real result. Never discard an earlier good output. |
| Context menu | Right-click or Shift+F10 targets the selected item. Separate removal from ordinary navigation. | Escape returns to the item. Removing a reference must never silently delete the source. |
| Drop | Accept supported files only, show the proposed destination and validate before import. | Provide a native picker. Report individual failures. Voice rights require separate affirmative review. |
| Undo and redo | Ctrl+Z and Ctrl+Y target the focused editor. Group one drag into one reversible operation. | Use a named confirmation for irreversible actions. Preserve saved clips outside the edit stack. |
| Navigation | Label activates the default tool, arrow opens related routes. Ctrl+K searches aliases and local items. | Escape restores focus and the previous query. Never run generation from a search result. |
| Playback | Space toggles playback outside a text editor. Scrub and accurate numeric time entry address the same playhead. | Changing source stops the previous audition. Mute and volume affect the intended scope only. |
| Text entry | Ctrl+Enter generates only if ready and IME composition has ended. Tab and Shift+Tab move through named groups predictably. | Retain original Unicode and undo history across model changes and pane collapse. |
| Motion | Use native transitions, 80 ms hover and up to 160 ms for pane changes. | Respect disabled animation and Windows reduced motion. No decorative motion. |

Use scope-aware navigation and a single command eligibility function in the future MVVM design. Compute geometry from the actual client. Never use preview coordinates as production layout values.
