# Voice data and consent on Windows

## What stays on the PC

| Surface | Protection and retention |
|---|---|
| Dataset, grants and history | Existing SQLite tables, including recording names, transcripts and private source WAV blobs, remain readable to users with database access. Revisions retain earlier media. Ordinary draft text can also include a sensitive script. |
| New conditioned profile | An additive VoiceProfiles table holds opaque keys, dataset and revision links, version and encrypted payloads. Windows current-user DPAPI protects the serialized card and preview separately. Profile size counts both protected blobs. Linked source media, file system overhead and history are separate. |
| Inference | The worker receives a script and limited audio via an application-owned leased stage. Temporary WAVs are clear on disk. The reference vector and private take exist in memory. No persistent vector file is written. The stage is disposed after the job and startup cleans abandoned leases. Crash remnants, paging, journals and backups can persist. |
| Exports | A deliberate export writes an ordinary audio file to the chosen path. Access requires redistribution in addition to synthesis and conversion. The operator controls its destination and subsequent sharing. |

Current-user [Windows data protection](https://learn.microsoft.com/en-us/windows/win32/api/dpapi/nf-dpapi-cryptprotectdata) uses the existing account context with prompts disabled. Keep the same Windows profile available for recovery. A copied database alone may be insufficient to recover a protected preview. Other processes running as that user may also decrypt it. Protect the computer, Windows sign-in, backups and synchronization settings. Never put private material in source control, shared review output or logs. The app does not automatically upload references.

## Rights through the lifecycle

- Storage confirmation permits local review. An operator records the owner, source, date and evidence reference where required. Keep the original grant separately. The application cannot authenticate the speaker, validate documents or decide licensing questions.
- Both speech synthesis and reference conversion must be permitted. Training, commercial use, redistribution and dataset sharing remain separate. Granting a use in the app cannot expand a third-party model license.
- The current revision, date, archive state, sample integrity and linked grant matter. Loading, job start, polling, result acceptance, save, playback, reuse and export enforce the applicable checks. An edit invalidates the old card even when the recording still exists. Reconfirm and create a new preview for a valid revised source.
- Withdrawing the shared grant invalidates linked copies, in-flight results and future use. Cancellation may wait for a model operation to finish. Existing profiles can remain visible as blocked. Withdrawal cannot erase independent reimports, earlier exports, legacy references or backups. Deleting a profile preserves the source. Review dependencies in Dataset manager before removing shared data. Logical removal cannot guarantee physical erasure.

## Future protection design

Before migrating originals, inventory disk space, journal and backup behavior. Prototype per-record encryption with a Windows-protected key, versioned envelopes and authenticated reads. Preview recovery under account loss and transfer, then require an explicit opt-in. Write new copies transactionally, verify each decoded hash, preserve rollback and test interruption and low-space cases. No bulk rewrite or account migration ran in V9.
