# Signature V5 · Phase 4A

V4 is approved. The Windows app remains WinUI 3 on .NET 10 with its existing local engine, database, player and model catalog. The legacy tools remain accessible. Review [Windows evidence](WINDOWS_VALIDATION.md) and [open limits](KNOWN_LIMITATIONS.md) before interpreting the scope below.

## Existing destinations

- Home brings forward new work, the recovered draft, recent projects and setup guidance for an empty installation.
- Text to speech provides a direct Tiny Swara review when Bengali requires a pack. It guards against late text events after navigation, keeps editor position and settings, and shares time formatting and take selection with history.
- Voice library pairs search and ordering with model availability, terms, saved previews, favorites and a return to the editor.
- Regional voices connects the offline map to district selection, search and reset. General Bengali is separate from evidence of a regional variety.
- Voice Lab clarifies device choice, recording rights, levels, pauses and the path from recording to evaluation. Training remains outside this review.

## New destinations

| Workspace | Native behavior | Boundary |
|---|---|---|
| First-run setup | Skippable introduction, local processing, privacy, hardware and optional packs | No account or automatic installation |
| AI model manager | Local and available models, language, size, known hardware guidance, terms, review, progress, refresh and removal confirmation | Catalog information cannot predict voice quality |
| Generation history | Search, voice and date filters, preview, select, restore, compare, export and confirm deletion | The selected audio can differ from the draft |
| Background tasks | Pending and active work, progress, success, cancellation and errors | Latest 50 entries per session. One current operation. Retry limited to eligible downloads |
| My voices | Local references, source, rights, details, preview, naming, favorites, ordering, guarded deletion and Voice Lab | Historical source may be unknown. Only empty state exercised |

## Recovery points

Commit 576eeec integrates the ten destinations and regression tests. Review runs exposed clipped rows and stale editor callbacks. Commit 3f9ab62 refines filter alignment, pause and status feedback and adds resize probes. Retain the local 26-page V5 review, 41 original captures and measurements. The [90 views](FEATURE_MATRIX.md) and [489 workflows](FEATURE_PARITY_MATRIX.md) use different units. No new workflow was promoted to verified.
