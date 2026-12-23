# Signature implementation matrix

See the [concept files](design/SCREEN_INVENTORY.md) and [workflow ledger](FEATURE_PARITY_MATRIX.md). IDs 01–45 cover workspaces and 46–90 cover related tools and states. After V9 the native destinations cover IDs 01–08, 11–15, 17–24 and 33–45. The 34 native workspaces have varying functional coverage. 11 remain pending. Supporting views are counted independently. See [Windows evidence](WINDOWS_VALIDATION.md). Designed preserves the reference where an older tool exists.

Tested includes a native capture or scoped interaction. Connected to backend indicates an exercised local data or synthesis path. Verified here applies only to the explicitly exercised local operations. Planned means further Signature validation is pending. Blocked records an environment or scope limit. The [Windows validation](WINDOWS_VALIDATION.md) records scoped partial changes separately.

| ID | Signature view | Native scope | Evidence | Boundary |
|---|---|---|---|---|
| 01 | Home | Native UI implemented | Tested | Draft, no packs and bounded Home |
| 02 | All tools | Native UI implemented | Tested | Voice discovery filter and map-only regional entry |
| 03 | Quickstarts | Native UI implemented | Tested | Ten single-action rows and separate briefs. Keyboard focus observed |
| 04 | Text to speech | Native UI implemented | Connected to backend | Piper, Tiny Swara F and M, conditioned reuse, selected private export and cancellation |
| 05 | Voice library | Native UI implemented | Connected to backend | List, grid, details, local catalog and conditioned profile selection |
| 06 | My voices | Native UI implemented | Connected to backend | [Protected preview after restart](VOICE_PRIVACY.md), profile controls and withdrawal |
| 07 | Instant voice cloning | Native UI implemented | Connected to backend | [Two synthetic Bengali references](INSTANT_VOICE_CLONING.md). Real speaker evaluation open |
| 08 | Professional voice cloning | Native UI implemented | Connected to backend | Native Voice training. Partial OpenVoice decoder adaptation with synthetic speech. Professional likeness unproven. |
| 09 | Voice design | Designed | Planned | Existing brief |
| 10 | Voice remixing | Designed | Planned | No new model |
| 11 | Regional voices | Native UI implemented | Tested | Offline map and list. No regional pack |
| 12 | Voice Lab | Native UI implemented | Tested | Capture UI only. No audio recorded |
| 13 | Dataset management | Native UI implemented | Connected to backend | [Private revisions and consent](DATASET_MANAGER.md), seek and local generation. Hardware capture open |
| 14 | Voice training dashboard | Native UI implemented | Connected to backend | Saved report, checkpoint controls and a generated reference comparison. |
| 15 | Voice changer | Native UI implemented | Connected to backend | Converted speech on a synthetic reference. No live mode. |
| 16 | Voice isolator | Designed | Planned | Existing audio tools only |
| 17 | Speech to text | Native UI implemented | Connected to backend | Two Bengali recordings through Zipformer. Separate Whisper translation has a known quality failure. |
| 18 | Subtitle editor | Native UI implemented | Connected to backend | Multiline edit, seek, saved speaker labels and timed text export. |
| 19 | AI dubbing | Native UI implemented | Connected to backend | Two corrected cues fit to the original audio length. Video Studio accepts the selected dub. |
| 20 | Audiobooks | Native UI implemented | Connected to backend | Two Bengali chapters assembled with first take reuse. |
| 21 | Podcasts | Native UI implemented | Connected to backend | Bilingual scripted dialogue, per-turn narrator and assembled episode. |
| 22 | Audio Studio | Native UI implemented | Connected to backend | Studio and named mixes with trim, split, join, locks, independent fades, volume automation, optional caption transfer and recovery as a copy. |
| 23 | Video Studio | Native UI implemented | Connected to backend | One video stream, selected audio and two optional subtitle tracks. MP4 and MKV tested. |
| 24 | Sound effects | Native UI implemented | Connected to backend | Six procedural sounds, local search, reuse, import and WAV export. Prompt inference pending. |
| 25 | Music generation | Designed | Planned | Existing planning brief |
| 26 | Image generation | Designed | Planned | Existing planning brief |
| 27 | Video generation | Designed | Planned | Existing planning brief |
| 28 | Avatar creation | Designed | Planned | Existing planning brief |
| 29 | Lip synchronization | Designed | Planned | No synchronization engine |
| 30 | Visual flows | Designed | Planned | Existing sequence planner |
| 31 | AI Producer | Designed | Planned | Existing planning brief |
| 32 | Conversational AI agents | Designed | Planned | Existing conversation brief |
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
| 43 | Settings | Native UI implemented | Tested | Hardware, storage, release channel and dictionary in the native shell. Manual release feed skipped. |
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
| 57 | Notifications | Native UI implemented | Planned | Last message access only |
| 58 | Export audio | Native UI implemented | Verified | WAV samples matched. Picker canceled |
| 59 | Help | Native UI implemented | Planned | Keyboard reference |
| 60 | Regional voices in dark mode | Native UI implemented | Tested | Dark regional browser |
| 61 | Home | Native UI implemented | Tested | Returning draft in dark mode |
| 62 | Speech in dark mode | Native UI implemented | Tested | Dark editor |
| 63 | Pronunciation | Native UI implemented | Planned | Local pronunciation rules |
| 64 | Advanced voice settings | Native UI implemented | Planned | Selection, pause and profile |
| 65 | Tool grid | Designed | Planned | Existing directory only |
| 66 | Documentary script | Designed | Planned | General script editor |
| 67 | Evaluation and versions | Native UI implemented | Planned | Guidance and existing tool links |
| 68 | Audio mixer | Native UI implemented | Connected to backend | Two-track local mix. No video lanes. |
| 69 | Character casting | Native UI implemented | Connected to backend | Per-turn speaker and voice assignment. Group action needs interactive testing. |
| 70 | Ordered flow steps | Designed | Planned | Existing sequence planner |
| 71 | Compare takes | Native UI implemented | Tested | Same text at two speeds |
| 72 | Model terms | Native UI implemented | Tested | Pack review dismissed |
| 73 | Cancel generation | Native UI implemented | Tested | Dismissal and stale token checks |
| 74 | Small speech | Native UI implemented | Tested | 624 x 451 with compact player |
| 75 | Expanded speech | Native UI implemented | Tested | Wide editor |
| 76 | Translation | Native UI implemented | Connected to backend | Whisper returns a separate English track. Unreliable Bengali translation. |
| 77 | Batch processing | Native UI implemented | Connected to backend | Local batch transcription across two files. Saved tracks skipped. |
| 78 | Speech detection | Designed | Planned | Existing planning brief |
| 79 | Embedded audio | Designed | Planned | Existing planning brief |
| 80 | Audio enhancement | Native UI implemented | Tested | Studio treatment controls and signal findings. No source separation claim. |
| 81 | Contrast study | Designed | Blocked | Windows contrast session unavailable |
| 82 | Create menu | Native UI implemented | Planned | Create flyout |
| 83 | Studio menu | Native UI implemented | Planned | Studio flyout |
| 84 | Automation menu | Native UI implemented | Planned | Automation flyout |
| 85 | Library menu | Native UI implemented | Planned | Library flyout implemented. Full traversal untested |
| 86 | Voices menu | Native UI implemented | Planned | Voice destinations |
| 87 | Training configuration | Native UI implemented | Connected to backend | Native local configuration. Training service tested separately from permission dialogs. |
| 88 | Export captions | Native UI implemented | Connected to backend | Native command and four file writers. System picker excluded from automated checks. |
| 89 | Short take selected | Native UI implemented | Verified | Selected short asset retained |
| 90 | Project context menu | Native UI implemented | Tested | Duplicate invoked, removal hidden for linked asset |
