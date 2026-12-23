# Local reference conditioning

## Boundary

The desktop owns consent, revisions, storage and result acceptance. The Python process renders one authorized job over the existing authenticated loopback connection. It does not open library.db or decide whether a speaker has consented. No enrollment, remote service, persistent embedding index, adaptation pass or weight change is involved.

1. CloneDesk renders five native steps from the observable CloneSession and the existing DatasetSession. The selected VoiceCard binds a dataset revision, unique clip IDs and source voice. The four choices are swara, swara_m, en and swara_mix. The installed pack check needs tone plus the corresponding source packs. Older general speech routes retain their model and terms checks.
2. Conditioning.Prepare validates the card and asks DatasetStore to authorize the complete purpose set. The selected set has one to six unique 2–25 second clips in Ready or Review manually state under the general check. Each clip is opened from the current store and rewrapped as PCM in a leased AudioStage. Recheck the permit before dispatch.
3. A private Order carries text, voice, speed, pause, explicit consent, the staging key and sample IDs. No original path, speaker label, transcript metadata or evidence document is needed. The worker validates the request shape and stage and rejects a pre-existing output. It decodes mono 22,050 Hz signed 16-bit input with a duration bound. It rejects duplicate PCM, missing clips and nonfinite target vectors.
4. In ai-engine/conditioning.py, openvoice_target encodes each reference and averages the vectors at equal weight in float32. render_private passes the target to Studio.render. Tiny Swara or Piper supplies timing and pronunciation. The existing converter changes tone on each speech segment. Any failure discards the private result. The worker clears cached sessions before and after work. Allocator memory may stay resident.
5. Job polling rechecks permission while the worker runs. Cancellation is cooperative between operations. DatasetStore.AcceptVoice revalidates the source and any saved profile through the transactional store before use. SaveVoice validates a nonempty mono preview with a 16,000,000 byte ceiling. Regeneration from a saved profile loads the authorized sources again.
6. The shared player reads the private selection under a permission guard. The editor limits the private script to 5,000 characters and limits returned WAV files to 64,000,000 bytes. Export rechecks access and redistribution. The ordinary project library receives no private asset. See [privacy limits](VOICE_PRIVACY.md).

## Replacing a model

Keep the consent and playback boundary in the desktop. A new converter needs an explicit catalog entry, pinned files and terms, compatible language sources, request validation, its own encoder and conversion adapter, bounded progress and cancellation, and [new Windows evidence](WINDOWS_VALIDATION.md). Version the profile contract if voice or embedding semantics change. Never silently reinterpret an existing card. A new pack needs an independent review of code, weights and data.

## Tests

DatasetTests covers the new migration, exact scope, stale revisions, linked copies, loaded profiles after expiration or deletion, staging, protected persistence and rollback. test_conditioning.py isolates validation, worker errors and cancellation. scripts/check_conditioning.py is a separate opt-in model run. Preserve that distinction when reporting results. No personal recording is required for these checks.
