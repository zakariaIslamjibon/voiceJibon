# Coverage and remaining work

On 2026-12-20 the 489 workflow rows comprise 7 verified for a narrow local task, 180 with partial paths, 280 unstarted and 22 in research. The scoped verification rate is 7 ÷ 489 = 1.43%. The other 482 require further work. Counting a local subtask never establishes model quality, production readiness or vendor parity.

| Area | Work available | Missing evidence or implementation | Next test |
|---|---|---|---|
| Speech | Two base voices and script splitting | Emotion, phoneme editing, stream latency, accent and quality | Bilingual listening panel with consent |
| Voices | Tone transfer, pooled embeddings and held-out decoder training | Speaker encoder training, authorized corpus, export portability | Held-out speaker similarity and intelligibility |
| Studio | Mono mixes, offsets, effects, trim and captions | Multi-project timelines, video, automation and crash recovery | Save, reopen and compare render |
| Dubbing and books | Audio replacement and chapter assembly | Diarization, video timing, PDF, script generation and recovery | Measure drift on corrected cues |
| Generative media | Import existing audio | No music, prompt effects, image, video, avatar or lip-sync provider | Validate weights, memory and consent before UI work |
| Automation | Private service endpoints and source Python client | No graph runner, AI Producer, conversation host, full SDK or collaborative workspace | Harden capability boundaries and cancellation |
| Administration | Single-user data directory | No enterprise identity, hosted marketplace, telephony or sharing service | Review external cost and data processing |
| Deployment | Local installer and channel lookup | No trusted auto-install or rollback, unresolved distribution terms | Clean-machine upgrade and recovery tests |

The full [matrix](FEATURE_PARITY_MATRIX.json) contains workflow IDs, category references, intended inputs and outputs, licensing assumptions, evidence and implementation gaps. Partial rows often share a component and still need individual acceptance tests. Additional discoveries have a separate [alternatives list](discovery.tsv). Researching means no local support is credited. No competitive speech quality measurements were performed.
