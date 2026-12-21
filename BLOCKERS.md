# Blockers and recovery

| Blocked outcome | Evidence and safe alternative | Resume when |
|---|---|---|
| Final design acceptance | One Windows host at scale 1.0. Native contrast themes, Narrator, multiple monitors and additional DPI settings need a suitable test session. Continue independent UI checks on the existing host. | Complete the open checks in docs/design/DESIGN_QA_REPORT.md. |
| New functional and engine work | Current owner direction limits work to design and preservation of existing behavior. | Explicit design approval after review. |
| Nested CLI tool execution on this desktop | A detached turn returned VJ_BLOCKED. The shell reported "registered Core process has no package identity". The same error occurred with a direct Codex sandbox probe. Continue in the authorized desktop session. | Retry CLI work only when the normal sandbox probe succeeds. Do not override its policy or package identity. |
| Human Bengali accuracy and voice similarity | Synthetic tests only. Keep recording, cloning and dataset use opt-in. Improve normalization, segmentation and validation independently. | A corpus with documented rights and independent listeners is available. |
| Public Windows binaries | Local unsigned upgrade passed. No independent installation machine, signing identity or complete redistribution review. Publish audited source only. | Complete the gates in docs/Audit.md. |
| Universal acceleration | GTX 1650 only. Repeated DirectML speaker embedding crashed. Use CPU for frozen features. | Retest driver and device combinations on available hardware. |
| Exhaustive vendor inventory | 489 scoped rows plus 595 indexed operations. Review nested options, SDK differences and vendor scope independently. | Update the documented discovery snapshot and verify each addition. |

For operational failures see the per-checkout checkpoint reported by Development-Status.ps1. Leave authentication, approval, usage and trust restrictions intact. Retry only after their cause is resolved. See [product limitations](KNOWN_ISSUES.md).
