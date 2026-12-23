# Signature V7 · Final Phase 4B review

Starting at a4a68e7, the owner retained V6 and requested narrower refinements. The shell, navigation, typography, storage and inference contracts remain in place.

- **3d5bf49** groups voice discovery, labels the map and separates planning. Ten Quickstarts use a single named button per row. Projects distinguish editable scripts, imported audio and generated recordings. Short list rows and a height-aware shared player preserve controls. Delete and replacement confirmations default to cancellation. Unlinking now has a separate confirmation.
- **Recovery** stores a local PCM digest after successful nonprivate preview. Locate file verifies a staged local mono 22,050 Hz 16-bit PCM WAV outside application storage. It rechecks links, requires the sample match for linked and generated items and never replaces an existing destination. Only older unlinked imports without a digest rely on explicit user identification. Internal names are in File details. Private references stay separate.
- **7b56a62** keeps the first line of Bengali above both docks at the shortest tested size. See [native results](WINDOWS_VALIDATION.md) for the keyboard path, real recovery, restart, limitations and five private samples.
- The [workflow inventory](FEATURE_PARITY_MATRIX.md) preserves its status counts. [Phase 4C](PHASE_4C_DESIGN.md) consists of five proposals only. The owner review is the next decision.

# Signature V6 · Phase 4B

The owner approved V5. Work continued from 3445c9e on codex/signature-native-pilot. The native shell, session view model, SQLite library, model terms and shared audio infrastructure remain in place. No new inference backend, model training, product license change or release.

## Implementation

- 7155f86 connects All tools, Quickstarts, Projects, Asset library and Templates. Eleven tool categories distinguish local commands, missing packs and planning briefs. Ten starting paths use existing services. Eleven original English and Bengali starter scripts create independent editable projects.
- 3793b24 preserves linked selections, uses compact filters and improves recovery. Home lists recent scripts and audio by type and date alongside favorite tools. Setup folds device details. History marks the selected row, reads WAV durations and displays recorded speed. My voices explains what a private reference is.
- The desktop keeps project documents under project/ in existing preferences. An independent ID allows duplicate titles. A switch writes the new document, current draft and settings together. A pre-existing unassigned draft is retained as its own project. Scripts share audio by ID, including across duplicates. Opening a legacy narration can derive a script from its recorded settings. Original items stay in the media library.
- Files referenced by a script, voice profile, timeline or audiobook are protected. The project information dialog lets the user choose and unlink media. Deleting a project leaves audio intact. Missing copies have manual restore guidance. General audio excludes private references. Music and effects are optional classifications, with no synthesis claim.

See [Windows evidence](WINDOWS_VALIDATION.md), [limits](KNOWN_LIMITATIONS.md) and [remaining workspaces](WORKSPACE_MIGRATION_PLAN.md). All 489 requirements and 90 views remain. Five library entries now have partial evidence. No new end-to-end acceptance was claimed.
