# Phase 4C.2 · V9 owner review

The owner approved V8. ID 07 and the targeted dataset changes are ready for review on codex/signature-native-pilot. Local evidence includes 53 native captures, 18 audio files, logs and a 29-page PDF. Stop for [owner feedback](NEXT_STEPS.md). No professional training or regional recording collection has started.

| Checkpoint | Scope |
|---|---|
| 262521c | V8 approved Windows dataset and rights foundation |
| 44c7c01 | Scoped worker, protected profiles, cancellation and revocation tests |
| c13d34c | Five native steps, V8 refinements, reusable private audio, editor integration and Windows qualification |

Use [the guide](INSTANT_VOICE_CLONING.md), [worker architecture](REFERENCE_CONDITIONING.md), [model decision](VOICE_MODEL_COMPARISON.md), [privacy](VOICE_PRIVACY.md), [Windows tests](WINDOWS_VALIDATION.md) and [limitations](KNOWN_LIMITATIONS.md). Ten entries in the [ledger](FEATURE_PARITY_MATRIX.md) now carry scoped evidence. Four advanced to partial. Full speaker assessment remains open.

## Worker checkpoint

V8 approved at 262521c. Scope is instant reference conditioning, targeted V8 follow-up, tests and V9 owner evidence. Keep training and the other workspaces out of this milestone.

The new private worker consumes one to six authorized samples. The local qualification script used two generated speech references with verified Tiny Swara, Piper and OpenVoice ONNX packs in .local/qualification/voiceJibon/models. Keep .local/v9cpu1 and .local/v9gpu1 private. All seven CPU cases rendered, including mixed text and 775 characters. DirectML ran the first case. No similarity score or personal recording. The protected profile store, dependency protection, staging and permit checks passed the isolated desktop suite with 93 passing and one feed skip.

Keep this branch and the V8 profile. Never publish private evidence or weights.

## Native checkpoint after 44c7c01

The five steps, V8 refinements, library and editor now run together. A clean Windows profile produced a two-sample Bengali preview, restored a protected profile on restart and exported the selected new take in four formats. Two more active requests covered cancellation and linked withdrawal. The no-pack profile surfaced recovery. See local output/reports/native-v9/checks.txt and the 53 native captures. Release passed with zero errors or warnings. Desktop 94 passed and one feed skip. Isolated engine 26 passed, six skipped, two deselected and one warning. Development suite seven passed. The final review records measured signal checks separately from human assessment.
