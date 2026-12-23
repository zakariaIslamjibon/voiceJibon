# Windows design review

The owner declined all three options for production. [Signature](SIGNATURE_REVIEW.md) is the current round 02 proposal.

## Round 01 · historical review · 2026-12-21

**Awaiting owner selection.** The native design at 07fab37 was rejected. All 17 images here are independent vector proposals. They establish no implemented behavior. [Audit](UI_AUDIT.md) · [Research](COMPETITOR_UX_RESEARCH.md) · [Navigation](INFORMATION_ARCHITECTURE.md) · [Native review still required](VISUAL_QA_REPORT.md)

## A · River — recommended

A compact dark rail anchors pale work surfaces. A green accent identifies the next action. An original river landscape identifies the current draft, while working editors give that space back to text and controls. The catalog, script, manuscript and mix each have a different composition.

![River home](concepts/A-home.svg)

| Start and find | Create and listen | Manage and adapt |
|---|---|---|
| [Home](concepts/A-home.svg) | [Text to speech](concepts/A-speech.svg) | [Regional voices](concepts/A-regional.svg) |
| [All tools](concepts/A-tools.svg) | [Audiobooks](concepts/A-books.svg) | [Settings](concepts/A-settings.svg) |
| [Quickstarts](concepts/A-quickstarts.svg) | [Studio](concepts/A-studio.svg) | [Compact speech](concepts/A-compact.svg) |
| [Voice library](concepts/A-voices.svg) | [Dark speech](concepts/A-dark.svg) | [Component rules](COMPONENT_CATALOG.md) |

![River speech](concepts/A-speech.svg)

## B · Splice

Open on a session. Move between production stages above a persistent media pool. Source selection and playback survive the change from script to arrangement. Amber distinguishes editing actions from mint audio. The extra pane sacrifices reading space and requires a useful first-run state before a clip exists.

[Home](concepts/B-home.svg) · [Speech](concepts/B-speech.svg) · [Arrangement](concepts/B-studio.svg)

![Splice speech](concepts/B-speech.svg)

## C · Folio

Start at a personal library. Navigate a book through its outline, write on a paper surface and cast the narrator in the margin. The serif manuscript and clay accent distinguish authored text from system commands. Long-form work benefits most. Mixing and model administration need explicit exits from the document context.

[Home](concepts/C-home.svg) · [Speech](concepts/C-speech.svg) · [Audiobooks](concepts/C-books.svg)

![Folio speech](concepts/C-speech.svg)

## Decision basis

The comparison uses the same two-sentence script and the same two isolated takes. This is an inspection of proposed paths. No participant study or timing data is implied.

| Task | River | Splice | Folio |
|---|---|---|---|
| Resume narration | Open script on Home | Select Speech with session retained | Select script from library |
| Discover unavailable tools | Status on each catalog entry | Browse tools from session | Global search or tools rail |
| Audition and change voice | Selected narrator previews separately | Voice channel beside source | Margin selector keeps text visible |
| Edit one chapter | Outline, manuscript, cast inspector | Book tool changes context | Dedicated reading surface and contents |
| Arrange audio | Studio uses both rows and full width | Persistent media pool best for repeated edits | Requires leaving document view |
| Check regional readiness | Named rail item and Home entry | Map icon needs a label | Research notes from library |
| Work at small widths | Inspector opens on demand | Media pool competes with timeline | Library and margin compete with text |

River best covers an initial task, a return visit and a specialist edit with the same navigation. Its main risk is competing actions when height is constrained. Test the collapsed inspector and fixed action row first. Keep source timing from Splice inside Studio and Folio's reading measure inside Audiobooks. Approving a direction would authorize native design work only. Final visual acceptance requires a second owner decision.
