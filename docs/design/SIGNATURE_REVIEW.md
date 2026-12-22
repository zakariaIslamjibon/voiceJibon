# voiceJibon Signature · Windows review 02

**Approved as the foundation of the [native pilot](../PROJECT_STATUS.md).** Round 01 proposals A, B and C remain archived at 8be3796. The owner declined all three as production directions. The native baseline remains 07fab37. Nothing in this review implements a desktop control or expands functional acceptance.

## Local deliverables

* Open `output/pdf/voiceJibon-signature-design-review.pdf` from the repository root. This is also the offline navigation prototype. Pages 2 and 3 index all 90 views. Select a row, a navigation label, a group chevron or a linked command. The top strip always offers both indexes and adjacent views. The three closing pages explain the choice, routes and evidence limits.
* Individual PNGs are in `output/design/signature/`. See [the manifest](SCREEN_INVENTORY.md) for filenames and page numbers. The review files are intentionally local. No executable, web frontend, active script or media attachment is required by the PDF.
* Use [architecture](INFORMATION_ARCHITECTURE.md), [tokens and typography](DESIGN_SYSTEM.md), [components](COMPONENT_CATALOG.md), [flows](USER_FLOWS.md), [interaction states](SIGNATURE_INTERACTIONS.md), [accessibility](ACCESSIBILITY.md), [evidence](VISUAL_QA_REPORT.md) and [research](SIGNATURE_RESEARCH.md) together. The [workflow ledger](../FEATURE_PARITY_MATRIX.md) remains authoritative for functional claims.

## Alternatives assessed on the same tasks

| Task | A · River | B · Splice | C · Folio | D · Signature |
|---|---|---|---|---|
| Resume a script | Large illustrated lead | Session selected first | Book first | A compact project cover, one text excerpt and a resume command |
| Find a tool | Category cards | Media pool and browser | Library navigation | Default list with adjacent status, action and favorite. Grid optional |
| Generate speech | Inspector and repeated waveforms | Persistent transport and pool | Page and margin | A script, a compatible selector and one player only after completion |
| Discover Bangladesh | Development group | Map icon | Research link | Named rail destination and Home shortcut independent of Voice Lab |
| Edit a clip | Split source and mix | Precision arrangement | Requires leaving reading view | Collapsed rail, source pool, time monitor, selected clip properties, mixer view |
| Narrate a chapter | Outline and casting | Limited writing space | Best manuscript focus | Same outline and reading measure as Folio with shared commands |
| Set up safely | Model list on Home | Technical status strip | Models in library | Setup when needed. Device readings stay in training and diagnostics |

The proposed compromise favors text and primary actions over decorative surfaces. It costs one extra step to inspect infrequent model details or the mixer. Test the default action versus chevron distinction, the recognizability of compact icons and the location of history first. This is a design judgment with no participant timings.

## Implementation recommendation after approval

1. Preserve route aliases, commands, persistence and model-specific eligibility. Build a WinUI resource dictionary, native title area, rail and scope-aware command list. Preserve system caption behavior, snap, native pickers and drag regions.
2. Prove Home → Speech → Tasks → History → Export in a disposable profile. Compare the saved script, language runs, file and cancellation behavior with the baseline. Keep ordinary desktop builds independent from the review harness.
3. Connect library, consent and regional discovery. Implement the book and audio workspaces against existing capabilities. Test keyboard editing and timeline alternatives. Retain session-only brief semantics where appropriate.
4. Migrate remaining routes and capture matched views. Recheck the 25 layout conditions in dedicated Windows sessions. Fix and recapture before the next owner decision. Only that later decision can open functional expansion. No training or release follows automatically.
