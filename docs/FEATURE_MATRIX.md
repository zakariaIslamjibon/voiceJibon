# Signature implementation matrix

The [correction record](design/WINDOWS_POLISH.md), [Signature Windows review](design/SIGNATURE_WINDOWS.md) and [Windows evidence](WINDOWS_VALIDATION.md) cover the native design. IDs 01–45 are all present in the x64 app and were captured in light, dark and compact views. IDs 46–90 are accounted for by supporting states, menus, dialogs and surfaces. They are not 45 separate pages. Retain the historical [concept index](design/SCREEN_INVENTORY.md). The [workflow ledger](FEATURE_PARITY_MATRIX.md) separately measures functional support.

Tested means a scoped capture or interaction. Connected to backend means the named data or processing path has been exercised, sometimes during an earlier documented run. Verified applies only to the recorded local operation. No score for model quality, commercial parity or accessibility is implied.

| ID | Signature view | Native scope | Evidence | Boundary |
|---|---|---|---|---|
| 01 | Home | Native UI implemented | Tested | Resume, import, setup and recent readings |
| 02 | All tools | Native UI implemented | Tested | Voice discovery filter and map-only regional entry |
| 03 | Quickstarts | Native UI implemented | Tested | Ten single-action rows and separate briefs. Keyboard focus observed |
| 04 | Text to speech | Native UI implemented | Connected to backend | Piper, Tiny Swara F and M, language recovery, long draft, conditioned reuse, selected private export and cancellation |
| 05 | Voice library | Native UI implemented | Connected to backend | List, grid, details, local catalog and conditioned profile selection |
| 06 | My voices | Native UI implemented | Connected to backend | [Protected preview after restart](VOICE_PRIVACY.md), profile controls and withdrawal |
| 07 | Instant voice cloning | Native UI implemented | Connected to backend | [Two synthetic Bengali references](INSTANT_VOICE_CLONING.md). Real speaker evaluation open |
| 08 | Professional voice cloning | Native UI implemented | Connected to backend | Native Voice training. Partial OpenVoice decoder adaptation with synthetic speech. Professional likeness unproven. |
| 09 | Voice design | Native UI implemented | Tested | Tone and delivery brief, Bengali reading and handoff. No new voice synthesis model. |
| 10 | Voice remixing | Native UI implemented | Tested | Adjust timing and compare a reading. No learned voice remix. |
| 11 | Regional voices | Native UI implemented | Tested | Responsive map and list with shared district selection. No qualified regional pack |
| 12 | Voice Lab | Native UI implemented | Tested | Capture UI only. No audio recorded |
| 13 | Dataset management | Native UI implemented | Connected to backend | [Private revisions and consent](DATASET_MANAGER.md), seek and local generation. Hardware capture open |
| 14 | Voice training dashboard | Native UI implemented | Connected to backend | Saved report, checkpoint controls and a generated reference comparison. |
| 15 | Voice changer | Native UI implemented | Connected to backend | Converted speech on a synthetic reference. No live mode. |
| 16 | Voice isolator | Native UI implemented | Tested | Noise sampling, three reduction strengths, clean and removed-sound outputs. No speaker or music stem separation. |
| 17 | Speech to text | Native UI implemented | Connected to backend | Two Bengali recordings through Zipformer. Separate Whisper translation has a known quality failure. |
| 18 | Subtitle editor | Native UI implemented | Connected to backend | Multiline edit, seek, saved speaker labels and timed text export. |
| 19 | AI dubbing | Native UI implemented | Connected to backend | Two corrected cues fit to the original audio length. Video Studio accepts the selected dub. |
| 20 | Audiobooks | Native UI implemented | Connected to backend | Two Bengali chapters assembled with first take reuse. |
| 21 | Podcasts | Native UI implemented | Connected to backend | Bilingual scripted dialogue, per-turn narrator and assembled episode. |
| 22 | Audio Studio | Native UI implemented | Connected to backend | Studio and named mixes with trim, split, join, locks, independent fades, volume automation, optional caption transfer and recovery as a copy. |
| 23 | Video Studio | Native UI implemented | Connected to backend | One video stream, selected audio and two optional subtitle tracks. MP4 and MKV tested. |
| 24 | Sound effects | Native UI implemented | Connected to backend | Six procedural sounds, local search, reuse, import and WAV export. Prompt inference pending. |
| 25 | Music generation | Native UI implemented | Tested | Composition, timing, lyrics and reference. No music inference. |
| 26 | Image generation | Native UI implemented | Tested | Reference, prompt, aspect and dimensions. No image generation. |
| 27 | Video generation | Native UI implemented | Tested | Shot reference, frame count and motion. No generative video. |
| 28 | Avatar creation | Native UI implemented | Tested | Presenter, permission and performance plan. Animation unavailable. |
| 29 | Lip synchronization | Native UI implemented | Tested | Picture, audio and offset planning. No synchronizer. |
| 30 | Visual flows | Native UI implemented | Connected to backend | Ordered audio effects, port validation, reordering, intermediate copy, cancellation and replay. No branching. |
| 31 | AI Producer | Native UI implemented | Tested | Production outline, manual checklist, project links and reference. No autonomous execution. |
| 32 | Conversational AI agents | Native UI implemented | Tested | Session agents, instructions and rehearsal. No live agent or retrieval model. |
| 33 | Projects | Native UI implemented | Connected to backend | Mixed draft restart, contextual actions and linked take |
| 34 | Asset library | Native UI implemented | Connected to backend | Long Unicode name, Windows backup picker and WAV sample match |
| 35 | Templates | Native UI implemented | Tested | Eleven scripts, independent project creation |
| 36 | Generation history | Native UI implemented | Tested | Bengali search, selection and Windows Save As |
| 37 | AI model manager | Native UI implemented | Tested | Pack state, filters and dismissed review dialogs |
| 38 | Background tasks | Native UI implemented | Tested | Live operation, cancellation and failure |
| 39 | Developer API | Native UI implemented | Connected to backend | Live worker health, filtered HTTP operations and schema export. |
| 40 | Integrations | Native UI implemented | Connected to backend | Bounded request file rendered through the local Python client. No external connectors. |
| 41 | Workspace management | Native UI implemented | Tested | Local workspace name and production switcher. No shared roles. |
| 42 | Usage analytics | Native UI implemented | Connected to backend | Local audio size and duration, aggregate JSON, current task and memory snapshot. |
| 43 | Settings | Native UI implemented | Tested | In-place appearance, recording links, keyboard help, hardware and storage. Manual release feed skipped. |
| 44 | First-run setup | Native UI implemented | Tested | Fresh profiles with and without packs |
| 45 | About voiceJibon | Native UI implemented | Tested | Assembly version, credits and license links. Browser links not exercised. |
| 46 | Empty editor | Native UI implemented | Tested | Empty native script editor |
| 47 | Bengali script | Native UI implemented | Tested | Bengali text and compatibility hint |
| 48 | Mixed language script | Native UI implemented | Tested | Mixed input and section guidance |
| 49 | Missing model | Native UI implemented | Tested | Missing pack with preserved draft |
| 50 | Generating speech | Native UI implemented | Tested | Running job and cancellation prompt |
| 51 | Generation failed | Native UI implemented | Tested | Review-only rejection and recovery |
| 52 | Generated audio | Native UI implemented | Connected to backend | Measured peaks and shared transport |
| 53 | First visit | Native UI implemented | Tested | Empty project list |
| 54 | Home without models | Native UI implemented | Tested | Clean profile without packs |
| 55 | Compact speech | Native UI implemented | Tested | Generation dock with full transport |
| 56 | Command palette | Native UI implemented | Tested | Ctrl+K Bengali search, Enter opens saved project |
| 57 | Notifications | Native UI implemented | Tested | Notifications page and session entries. |
| 58 | Export audio | Native UI implemented | Verified | WAV samples matched. Picker canceled |
| 59 | Help | Native UI implemented | Tested | Shortcut guide, recovery, appearance and model links. |
| 60 | Regional voices in dark mode | Native UI implemented | Tested | Dark regional browser |
| 61 | Home | Native UI implemented | Tested | Returning draft in dark mode |
| 62 | Speech in dark mode | Native UI implemented | Tested | Dark editor |
| 63 | Pronunciation | Native UI implemented | Tested | Native pronunciation dialog dismissed with focus restored. |
| 64 | Advanced voice settings | Native UI implemented | Tested | Advanced inspector with speed and pause. |
| 65 | Tool grid | Native UI implemented | Tested | All tools directory in grid and list modes. |
| 66 | Documentary script | Native UI implemented | Tested | Scene order and bilingual narration retained across edits. Create a narration project explicitly. |
| 67 | Evaluation and versions | Native UI implemented | Tested | Guided and advanced Voice Lab, evaluation and versions. No training started. |
| 68 | Audio mixer | Native UI implemented | Connected to backend | Two-track local mix. No video lanes. |
| 69 | Character casting | Native UI implemented | Connected to backend | Per-turn speaker and voice assignment. Group action needs interactive testing. |
| 70 | Ordered flow steps | Native UI implemented | Connected to backend | Typed sequence planner and validated linear audio chain. |
| 71 | Compare takes | Native UI implemented | Tested | Same text at two speeds |
| 72 | Model terms | Native UI implemented | Tested | Pack review dismissed |
| 73 | Cancel generation | Native UI implemented | Tested | Dismissal and stale token checks |
| 74 | Small speech | Native UI implemented | Tested | 624 x 451 with compact player |
| 75 | Expanded speech | Native UI implemented | Tested | Wide editor |
| 76 | Translation | Native UI implemented | Connected to backend | Whisper returns a separate English track. Unreliable Bengali translation. |
| 77 | Batch processing | Native UI implemented | Connected to backend | Local batch transcription across two files. Saved tracks skipped. |
| 78 | Speech detection | Native UI implemented | Tested | Manual evidence review only. No classifier or identity inference. |
| 79 | Embedded audio | Native UI implemented | Tested | Local listening and transcript layout. No publishing service. |
| 80 | Audio enhancement | Native UI implemented | Tested | Studio treatment controls and signal findings. No source separation claim. |
| 81 | Contrast study | Native UI implemented | Tested | Display scale, contrast status, sample, focus and text size. Physical contrast session pending. |
| 82 | Create menu | Native UI implemented | Tested | Create flyout captured. |
| 83 | Studio menu | Native UI implemented | Tested | Studio flyout captured. |
| 84 | Automation menu | Native UI implemented | Tested | Automation flyout captured. |
| 85 | Library menu | Native UI implemented | Tested | Library flyout captured. |
| 86 | Voices menu | Native UI implemented | Tested | Voices flyout captured. |
| 87 | Training configuration | Native UI implemented | Connected to backend | Native local configuration. Training service tested separately from permission dialogs. |
| 88 | Export captions | Native UI implemented | Connected to backend | Native command and four file writers. System picker excluded from automated checks. |
| 89 | Short take selected | Native UI implemented | Verified | Selected short asset retained |
| 90 | Project context menu | Native UI implemented | Connected to backend | Project menu with bilingual collection save, revisit and filter. Previous duplicate path retained. |
