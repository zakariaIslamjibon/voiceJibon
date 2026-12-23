# Signature implementation matrix

See the [concept files](design/SCREEN_INVENTORY.md) and [workflow ledger](FEATURE_PARITY_MATRIX.md). IDs 01–45 cover workspaces and 46–90 cover related tools and states. V9 covers IDs 01–07, 11–13, 33–38 and 44, for 17 native destinations and 28 pending. See [Windows evidence](WINDOWS_VALIDATION.md). Designed preserves the reference where an older tool exists.

Tested includes a native capture or scoped interaction. Connected to backend indicates an exercised local data or synthesis path. Verified here applies only to short asset selection and matching WAV samples in V4 through V7. Planned means further Signature validation is pending. Blocked records an environment or scope limit. The [V9 validation](WINDOWS_VALIDATION.md) records scoped partial changes separately.

| ID | Signature view | Native scope | Evidence | Boundary |
|---|---|---|---|---|
| 01 | Home | Native UI implemented | Tested | Draft, no packs and bounded Home |
| 02 | All tools | Native UI implemented | Tested | Voice discovery filter and map-only regional entry |
| 03 | Quickstarts | Native UI implemented | Tested | Ten single-action rows and separate briefs. Keyboard focus observed |
| 04 | Text to speech | Native UI implemented | Connected to backend | Piper, Tiny Swara F and M, conditioned reuse, selected private export and cancellation |
| 05 | Voice library | Native UI implemented | Connected to backend | List, grid, details, local catalog and conditioned profile selection |
| 06 | My voices | Native UI implemented | Connected to backend | [Protected preview after restart](VOICE_PRIVACY.md), profile controls and withdrawal |
| 07 | Instant voice cloning | Native UI implemented | Connected to backend | [Two synthetic Bengali references](INSTANT_VOICE_CLONING.md). Real speaker evaluation open |
| 08 | Professional voice cloning | Designed | Planned | Limited decoder adaptation only |
| 09 | Voice design | Designed | Planned | Existing brief |
| 10 | Voice remixing | Designed | Planned | No new model |
| 11 | Regional voices | Native UI implemented | Tested | Offline map and list. No regional pack |
| 12 | Voice Lab | Native UI implemented | Tested | Capture UI only. No audio recorded |
| 13 | Dataset management | Native UI implemented | Connected to backend | [Private revisions and consent](DATASET_MANAGER.md), seek and local generation. Hardware capture open |
| 14 | Voice training dashboard | Designed | Planned | Existing adaptation, no training run |
| 15 | Voice changer | Designed | Planned | Existing local conversion |
| 16 | Voice isolator | Designed | Planned | Existing audio tools only |
| 17 | Speech to text | Designed | Planned | Existing transcription path |
| 18 | Subtitle editor | Designed | Planned | Existing caption review |
| 19 | AI dubbing | Designed | Planned | Existing audio dubbing |
| 20 | Audiobooks | Designed | Planned | Existing chapter tools |
| 21 | Podcasts | Designed | Planned | No dedicated pilot |
| 22 | Audio Studio | Designed | Planned | Existing local Studio and timeline |
| 23 | Video Studio | Designed | Planned | No dedicated pilot |
| 24 | Sound effects | Designed | Planned | Existing planning brief |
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
| 39 | Developer API | Designed | Planned | Existing loopback interface |
| 40 | Integrations | Designed | Planned | Existing integration summary |
| 41 | Workspace management | Designed | Planned | Local workspace menu exists. The full workspace remains pending and is excluded from the native destination count. |
| 42 | Usage analytics | Designed | Planned | No analytics added |
| 43 | Settings | Designed | Planned | Existing preferences |
| 44 | First-run setup | Native UI implemented | Tested | Fresh profiles with and without packs |
| 45 | About voiceJibon | Designed | Planned | Existing credits and Help |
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
| 68 | Audio mixer | Designed | Planned | Existing timeline |
| 69 | Character casting | Designed | Planned | No new casting surface |
| 70 | Ordered flow steps | Designed | Planned | Existing sequence planner |
| 71 | Compare takes | Native UI implemented | Tested | Same text at two speeds |
| 72 | Model terms | Native UI implemented | Tested | Pack review dismissed |
| 73 | Cancel generation | Native UI implemented | Tested | Dismissal and stale token checks |
| 74 | Small speech | Native UI implemented | Tested | 624 x 451 with compact player |
| 75 | Expanded speech | Native UI implemented | Tested | Wide editor |
| 76 | Translation | Designed | Planned | No new translation service |
| 77 | Batch processing | Designed | Planned | Existing paragraph command |
| 78 | Speech detection | Designed | Planned | Existing planning brief |
| 79 | Embedded audio | Designed | Planned | Existing planning brief |
| 80 | Audio enhancement | Designed | Planned | Existing audio tools |
| 81 | Contrast study | Designed | Blocked | Windows contrast session unavailable |
| 82 | Create menu | Native UI implemented | Planned | Create flyout |
| 83 | Studio menu | Native UI implemented | Planned | Studio flyout |
| 84 | Automation menu | Native UI implemented | Planned | Automation flyout |
| 85 | Library menu | Native UI implemented | Planned | Library flyout implemented. Full traversal untested |
| 86 | Voices menu | Native UI implemented | Planned | Voice destinations |
| 87 | Training configuration | Designed | Blocked | No training changes |
| 88 | Export captions | Designed | Blocked | Caption work deferred |
| 89 | Short take selected | Native UI implemented | Verified | Selected short asset retained |
| 90 | Project context menu | Native UI implemented | Tested | Duplicate invoked, removal hidden for linked asset |
