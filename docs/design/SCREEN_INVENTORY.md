# Screen inventory and migration map

No destination has owner approval for the new design. These are intended entry points, independent of backend readiness. Use the original IDs in the [workflow ledger](../FEATURE_PARITY_MATRIX.md) and [screen index](../reverse-engineering/SCREEN_ANALYSIS.md). Index references below belong to that ledger. Direction letters in the [gallery](DESIGN_DIRECTIONS.md) have a separate meaning.

| Existing routes | Proposed destinations and state | Screen references |
|---|---|---|
| Home, All tools, Projects, Quickstarts | Resume and start, searchable directory, asset library with item details and relink, illustrated workflow or brief | A, T, S |
| Create speech | Text to speech with script, take history, compatible settings and scoped pronunciation rules | C |
| My voices, Voice design | Voice library with audition, custom reference, permission and training history. Keep voice design a brief. | B, D, X, Y |
| Regional voices | Division and optional district, self-described variety and session study notes. Separate disabled stages for speaker enrollment, dataset, recording, annotation, training, evaluation and model management. | W |
| Studio, Timeline | Source and arrangement in one audio environment. Preserve clip editing, effects, mix, comparison, voice change and diagnostics. Only show isolation when supported. | E, F, P |
| Audiobooks | Projects filter for books, import and recovery, chapter outline, manuscript and assignment. Preserve the current single-book boundary and warn before replacement. Show chapter output or regeneration only with matching audio. | O |
| Tools, Caption review | Direct entries for recording, transcription, timed cue review, audio dubbing and export. Keep corrected text and times on retry. | G, H, AE, N |
| Music, Sound effects | Arrangement brief with section notes and cue list with loop intent. No generated stems or sound. | J, AC, I |
| Images, Video, Avatar and sync | Composition brief, shot outline and consent-first cast notes. No generation or identity capture. | K, L, M |
| Flows, Producer, Conversation | Typed sequence plan, production checklist and turn outline. No runtime dispatch, automated handoff or live agents. | Q, R, AD, Z |
| Embedded audio, Speech detection | Delivery metadata and evaluation notes only. No publishing or detection. | AA, AB |
| AI models, Settings, Integrations | Installed and optional packs, terms and recovery, indexed preferences and local API information. Preserve existing service boundaries. | V, U, AF |

Onboarding belongs to empty Home. Show local storage, privacy and model setup with a skip path. Help is searchable by task and exposes keyboard commands. About shows creator, version and licenses. Pronunciation dictionaries should support scope and conflict review before bulk changes. Administration and usage analytics remain future work. Any later analytics view must identify the source and period of genuine local events. No hosted workspace, account roles or telemetry are implied.

## Captured baseline at 07fab37

The route catalog is [Workspaces.cs](../../src/VoiceJibon.Desktop/Infrastructure/Workspaces.cs). All 26 entries are included in the preview sweep.

| Area | Destinations | Current boundary |
|---|---|---|
| Workspace | Home, Projects, Quickstarts, All tools | Draft and model summary, project filter, 17 brief starters, directory |
| Speech | Create speech, My voices, Regional voices | Existing local narration and voice adaptation, geography and study notes only for regional work |
| Production | Studio, Timeline, Audiobooks, Tools, Caption review | Existing mono editing, mixing, chapters, transcription, caption text and audio dubbing |
| System | AI models, Settings, Integrations | Existing pack and preference actions. Integration summary is informational |
| Planning | Sound effects, Music, Images, Video, Avatar and sync, Voice design, Producer, Conversation, Embedded audio, Speech detection | In-memory briefs, no media creation, analysis, execution or publishing |
| Workflow | Flows | Typed sequence planning only |

Open designs include a full subtitle timeline, video and stem editors, free graph layout, multi-project organization, consent-backed participant onboarding, dataset review, speaker evaluation, administration, role and permission screens. A route does not certify a capability.
