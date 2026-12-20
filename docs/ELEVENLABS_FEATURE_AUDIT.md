# Public feature audit · 2026-12-20

This first pass covers four documentation areas with separate product or platform entry points, [ElevenCreative](https://elevenlabs.io/docs/eleven-creative/overview), [ElevenAgents](https://elevenlabs.io/docs/eleven-agents/overview), [ElevenAPI](https://elevenlabs.io/docs/api-reference/introduction) and [ReceptionAI](https://elevenlabs.io/docs/reception-ai/overview). A product count for the entire vendor ecosystem is unresolved. Mobile, help center, enterprise and partner material still require independent review.

The [public documentation index](https://elevenlabs.io/docs/llms.txt) and 122 cached section indexes yielded 1,134 unique documentation page paths ending in .md. This measures discovery, not pages reviewed in depth. The capability index exposed 18 first-level topics covering ads, dubbing, realtime, forced alignment, visual media, lip sync, music, deployment, effects, speech engine, recognition, dialogue, synthesis, voice conversion, isolation, remixing, voices and related model pages. Follow [research sources](RESEARCH_SOURCES.md) for live links.

## Counting method

The [workflow matrix](FEATURE_PARITY_MATRIX.md) tracks 467 requested tasks and 22 additional discovery leads. Requirements include local controls that may have no exact vendor equivalent. IDs are stable within each category, with VJ-28 reserved for additional findings. See [discovery records](discovery.tsv) for alternatives and technical gaps.

[Structured coverage](FEATURE_PARITY_MATRIX.json) also indexes 595 distinct method and endpoint pairs from five public schemas. These are protocol subentries. The first definition wins across overlapping specifications. Request fields exclude authentication headers where identified. Nested schema branches, error response semantics, stream lifecycle, detailed options, changes between versions and per-operation behavior remain under review. Neither document links nor route names demonstrate functional equivalence. No independent total of vendor subfeatures is available.

## Review procedure

Refresh the schemas with scripts/Research.ps1. Inspect changes against official public documentation and release notes. Record a new task only after checking for overlaps. Design from the user's input and desired result in independent language. Use licensed local components. Never collect private interfaces, copy vendor design or import vendor implementations. Attach reproducible test evidence to each narrow result, record remaining failure cases and review model permissions separately. Rebuild the ledger with scripts/audit.py. The snapshot date describes inventory generation. It does not certify every page or option.
