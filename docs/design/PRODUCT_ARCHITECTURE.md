# Desktop product architecture

Maintain the [existing composition](../Architecture.md). The shell owns navigation, search, jobs and playback. Editors own draft state. Only the existing media and engine paths may produce results. New planning editors keep notes in memory until exit. They cannot dispatch, open credentials, download assets or claim model readiness. Keep source file identity across multiple views. Use a preview-only data root for inspection.
