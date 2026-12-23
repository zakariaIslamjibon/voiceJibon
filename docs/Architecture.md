# Architecture

The [V8 dataset path](DATASET_MANAGER.md) stays in the desktop process and local FFmpeg. DatasetDesk and DatasetAudio use the observable DatasetSession, the existing WinUI shell, native pickers and shared XAML resources. DatasetStore uses short-lived SQLite connections to the same library.db. The additive EF migration creates DatasetRevisions, DatasetLinks and DatasetMedia. A transaction checks the current revision before publishing a snapshot or linking private PCM. AudioStage keeps an exclusive lease outside the public media directory. No cloud or model service receives this data.

IVoiceSource is a future contract. Authorize pins a saved revision and explicit purpose mask. Accept validates permission, integrity and revision before and after a transactional database callback. Copies share grants. Deletion rechecks dependencies and retains shared clips. These rules cover the private store. Existing legacy references and trained models remain separate.

WinUI 3 → session view model → desktop services → SQLite, media tools and loopback HTTP → bounded Python job queue → model adapters.

* App.xaml.cs composes the host and dependency injection. MainWindow owns navigation and session controls. CommunityToolkit.Mvvm supplies observable state. UI construction is still partly in code-behind. Shared XAML styles live in Design.xaml.
* Library uses EF Core SQLite with an explicit initial migration and an index by item kind and time. Audio IDs are parsed as GUIDs. Settings, draft, chapter state, tracks and transcripts are persisted as preference values. Ordinary media stays on disk. Private dataset media is stored separately inside SQLite.
* Media invokes FFmpeg with individual arguments and staged output. Mixdown uses stream providers. Sequence writes timed or consecutive clips. Player reads bounded sample buffers into 168 display bins.
* Engine spawns a private child with redirected pipes. It starts a new instance on the next connection after an exit. Pending work cannot currently survive process loss. Each job runs on one serialized worker. Cancellation is cooperative at chunk or training step boundaries.
* Python loads ONNX sessions on demand and uses PyTorch for optional partial decoder training. The ASR adapter uses whisper.cpp. See [contracts](API.md), [training limits](MODEL_CAPABILITY_MATRIX.md) and [security](../SECURITY.md).
* The portable runtime has its own CPython search path. No user site, model Python code, private model cache or API secret is packaged. Runtime files come from the local locked build environment.
