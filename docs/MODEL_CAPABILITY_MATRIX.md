# Local model capability matrix

The original baseline used CPU. See [GPU measurements](Acceleration.md) for the additional providers. The application retrieves files individually with revision and hash checks. See [catalog](../ai-engine/catalog.py) and [license review](../THIRD_PARTY_NOTICES.md).

| Pack | Approximate size | Input and output | Evidence | Limitation |
|---|---:|---|---|---|
| Piper LJ Speech | 64 MB | English to mono WAV | Real sentence and batch synthesis | Single speaker, confirm standalone terms |
| MMS Bengali VITS | 115 MB | Bengali script to audio | Real synthesis and mixed-language path | Noncommercial CC BY-NC 4.0, no listening study |
| OpenVoice V2 | 132 MB | Reference and source to converted audio | Conversion, decoder training, resume, inference | MIT, pooled embeddings in [multi-take mode](Training.md), no identity guarantee |
| Bangla Zipformer INT8 | 74 MB | Bengali speech to Bengali captions | Three synthetic short clips and multi-window job | CC BY-SA 4.0, see data terms, no mixed-language guarantee |
| Whisper Tiny Q5 | 33 MB | Recording to segments | English recognition on synthetic speech | MIT, [Bengali script failed on three samples](SPEECH_EVALUATION.md), accents and noise unqualified |

Auto switches engines across script boundaries. A voice can change at the boundary. Language recognition, synthesis and translation are different capabilities. No model in this set translates audio into arbitrary target languages.

## Replacing or extending a model

Start with the publisher's license, weight terms, data rights and consent requirements. Record a pinned source and digest. Run isolated CPU and memory tests with synthetic fixtures, including silence and malformed input. Expose a model only after verifying install, cancellation, failure cleanup, output validation, removal and offline restart. New providers for music, images, video, avatars, language planning and conversation remain unselected. A 4 GB display adapter alone does not establish feasibility.
