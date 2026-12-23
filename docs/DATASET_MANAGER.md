# Dataset manager and voice rights

Phase 4C.1 and 4C.2 · Signature V9 · Windows only

Open **Voices → Dataset manager** or find it with **Ctrl+K**. No voice pack, online account or subscription is needed. Use only recordings you are entitled to keep locally.

## Find and review a source

Status text and symbols distinguish Ready, Draft, Needs attention, Permission required, Expired and Withdrawn. Search the current recordings and check count, duration and local storage. Open the details to inspect rights and compatibility. Use the waveform and seek slider with elapsed and total time. With focus on the slider, use the arrow keys to change position. The general check describes a signal. A clean-looking waveform cannot establish permission or identity.

For **Instant Voice Cloning**, select one to six eligible samples of 2 to 25 seconds each. A change to the source requires a fresh preview. The action on a compatible dataset continues with that source. Linked profiles can prevent source deletion. Inspect dependencies and remove unneeded profiles separately.

## Make a collection

1. **Dataset information** stores a name and optional description. Choose Bengali, English, Mixed or Other. Expand the notes to add varieties, multiple division and district pairs, linguistic background, pronunciation, environment and native-speaker review. Locations and varieties are independent lists. A district makes no accent claim. Sylheti is the first research priority.
2. **Voice rights** starts with no owner selected. Select your own voice, an authorized speaker or a licensed dataset. Enter source, speaker identifier and grant date. Other speakers and licensed sources also need a permission or license reference. Keep original documents separately. The field stores text only. Select each permitted use, confirm private storage and review, then continue.
3. **Recordings** accepts several local files at once by picker or drop. It can also record through the existing Windows input device. Stop to import a capture. Leaving during capture discards that take. Play and pause use an independent private preview. Edit a name or transcript, replace a take or remove it from this revision. Replacement clears its current transcript. Earlier revisions retain the old copy.
4. **Recording quality** checks stored samples and displays issues. Listen for distracting noise, multiple speakers, inaccurate words and pronunciation. A flagged take may remain in a collection for review.
5. **Review and save** records a private revision. Saving performs no synthesis, conversion, training, sharing or export.

A new draft is written immediately. Field edits in the wizard use a 600 ms delay. Navigation and normal close flush pending draft edits. After a crash, resume the last committed step. Use **Save draft** to return to the list. **Cancel** opens a dependency preview. The default Cancel in that dialog preserves the draft. Use **Save changes** for edits to a completed dataset.

Search also covers recording names and transcripts alongside the collection, speaker, language, varieties and locations. Filter by draft, archive or permission status. Sort by updated time, name, duration, recording count or storage. Open the row menu to rename, duplicate, archive, restore, inspect changes or delete. Count, duration and size refer to the current clips. The size is logical WAV bytes, excluding historical copies, index overhead, staging space and SQLite journals. A shared copy need not occupy those bytes a second time.

## What a permission controls

Local confirmation is a statement by the operator. It cannot authenticate identity or establish legal authority. The local calendar date must be within the grant, including its last day. Changes to scope or provenance require renewed confirmation. Synthesis, reference conversion, model adaptation, commercial use, redistribution and dataset sharing are six separate flags. Local review alone enables none of them.

Duplicating a dataset shares its grant and recording links. Revising or withdrawing that grant changes all linked collections. Withdrawal is final, blocks playback and further use, and leaves local history for inspection or explicit deletion. Independent imports have their own grants. No cross-collection speaker recognition or external revocation service exists. A previously exported file, manual backup or legacy profile cannot be recalled.

The internal IVoiceSource boundary authorizes all requested flags against a saved, current, non-archived revision with intact audio. A permit pins that revision. Accept checks it before and after a database-only result callback in the same transaction. Any conflicting edit, expiry, revocation or missing audio rejects the result. Future consumers must supply the complete purpose set, check their own model and data terms and avoid publishing outside that transaction. The [instant workflow](INSTANT_VOICE_CLONING.md) now consumes explicitly selected samples after separate synthesis and conversion checks. The existing training and legacy reference paths remain separate. Reference conditioning leaves weights unchanged. Fine-tuning changes weights and needs a separate decision.

## Measurements

Local FFmpeg decodes WAV, FLAC, OGG, MP3, M4A, AAC and AIFF candidates to mono 22,050 Hz 16-bit PCM. Unsupported streams or strict decode failures reject the batch. Source WAV rate and channels are shown when available. For other formats the UI reports the source extension and describes the normalized copy. V8 exercised WAV files. No source file is edited.

| Signal | Interpretation for the stored copy |
|---|---|
| Level and duration | PCM sample count and RMS. Nonzero RMS is shown in dBFS. An all-zero signal requires replacement. |
| Quiet time | Fraction of samples in approximately 50 ms windows with RMS at or below 0.005. Above 50% quiet time or below 0.01 overall RMS needs attention. |
| Near full scale | Samples above 99.5% absolute full scale. A fraction above 1% suggests replacement. Smaller counts prompt manual review when no stronger issue applies. |
| Duplicate | Equal decoded PCM SHA-256 within the same collection rejects the whole batch. This checks matching samples, without estimating similarity. |
| Profile | General audio imposes no training-specific count or duration. The optional OpenVoice multi-take profile checks 3–12 recordings of 5–120 seconds each. Reserve a separate validation take. |

Ready describes these signal and profile checks only. No noise estimate, speech coverage, true-peak analysis, identity verification, automatic accent certification or perceptual rating is available.

## Storage and recovery

The additive migration uses DatasetRevisions, DatasetMedia and DatasetLinks in the local library database. A transaction appends a snapshot with a fresh revision ID and stable dataset and recording IDs. The store rejects stale writes. Streaming SQLite blobs hold private WAV copies separately from ordinary library items, generated takes and projects. Import stages use exclusive leases. Startup cleans abandoned application-owned wave files. Playback uses a temporary delete-on-close stream. Source paths and document attachments are not stored. File stems can appear as recording names.

- A missing or wrong-length copy appears in the library. Quality inspection and playback also verify PCM and format. Use **Locate file** or **Recover original** to restore matching samples of the same stored size. Use **Replace recording** for different samples.
- Removing a clip retains previous revisions. Deleting a dataset removes its revision history and only the media exclusive to that history. Review the affected datasets and retained bytes first. Cancel is the default. Revision history supports inspection, without a one-click rollback.
- Protect the Windows profile and any backups of library.db, including journals. Source media and metadata remain unencrypted. New profile payloads use [Windows protection](VOICE_PRIVACY.md). Logical deletion does not guarantee forensic erasure. Large collections, storage exhaustion, unsupported device configurations and further service integrations require qualification.

See [Windows evidence](WINDOWS_VALIDATION.md), [architecture](Architecture.md) and [limitations](KNOWN_LIMITATIONS.md).
