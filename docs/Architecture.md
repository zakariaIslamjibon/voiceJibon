# Architecture

## Local speech continuity

The current desktop scope is [Voice and Music](VOICE_MUSIC.md). The historical inventory is separate. A first ordinary render promotes a saved draft before requesting audio. The library commits item identity, settings, PCM identity, selection and applicable retry state together. Legacy adoption only links an explicit ordinary speech selection matching the script. Project unlinking clears related comparison and partial paragraph entries without deleting a shared recording.

For confirmed history removal, a per-take marker records a random staging suffix. A local transaction checks live links and removes the row and settings. Recovery restores the staged WAV when the row remains, or removes that staged copy after a committed delete. A conflicting target is left untouched. These safeguards apply to ordinary history takes and exclude protected voice storage. The interval between initial engine output and the first library commit still needs power-loss testing.

The [private dataset path](DATASET_MANAGER.md) uses DatasetDesk, DatasetAudio, the observable DatasetSession and local FFmpeg. The additive EF migration creates DatasetRevisions, DatasetLinks and DatasetMedia in library.db. A transaction pins the current revision before publishing a snapshot or linking PCM. AudioStage leases temporary storage outside public media.

IVoiceSource pins a saved revision and purpose mask. Accept checks authorization and integrity around a database callback. Linked copies share grants. In V9, CloneDesk and CloneSession use [reference conditioning](REFERENCE_CONDITIONING.md) to stage approved WAVs for the existing Python worker. A separate additive VoiceProfiles migration links the source revision and stores [protected payloads](VOICE_PRIVACY.md). No cloud processing. Training and legacy paths remain separate.

WinUI 3 → session view model → desktop services → SQLite, media tools and loopback HTTP → bounded Python job queue → model adapters.

* App.xaml.cs composes the host and dependency injection. MainWindow owns navigation and session controls. CommunityToolkit.Mvvm supplies observable state. UI construction is still partly in code-behind. Shared XAML styles live in Design.xaml.
* Library uses EF Core SQLite with an explicit initial migration and an index by item kind and time. Audio IDs are parsed as GUIDs. Settings, draft, chapter state, tracks and transcripts are persisted as preference values. Ordinary media stays on disk. Private dataset media is stored separately inside SQLite.
* Media invokes FFmpeg with individual arguments and staged output. Mixdown uses stream providers. Sequence writes timed or consecutive clips. Player reads bounded sample buffers into 168 display bins.
* Engine spawns a private child with redirected pipes. It starts a new instance on the next connection after an exit. Pending work cannot currently survive process loss. Each job runs on one serialized worker. Cancellation is cooperative at chunk or training step boundaries.
* Python loads ONNX sessions on demand and uses PyTorch for optional partial decoder training. The ASR adapter uses whisper.cpp. See [contracts](API.md), [training limits](MODEL_CAPABILITY_MATRIX.md) and [security](../SECURITY.md).
* The portable runtime has its own CPython search path. No user site, model Python code, private model cache or API secret is packaged. Runtime files come from the local locked build environment.
