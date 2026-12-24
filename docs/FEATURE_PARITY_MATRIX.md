# Workflow coverage

2026-12-24

490 workflow requirements in 28 categories. 37 verified for the stated local scope (7.55%), 220 partial and 211 not started. 22 additional workflows under research are included in the denominator. 595 distinct documented protocol operations are indexed separately.

This is a scoped local acceptance ratio, never a percentage of the entire vendor product. API operations may overlap workflows. Counts exclude protocol entries. The JSON contains evidence, related category links, planned inputs and outputs and a separate REST and WebSocket field index. Row numbers follow scope.json. Append new entries to retain IDs.

| ID | Category | Workflow | Local status | Evidence or gap | [Design](reverse-engineering/SCREEN_ANALYSIS.md) |
|---|---|---|---|---|---|
| VJ-08.01 | Speech | [Natural speech generation](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.02 | Speech | [Expressive speech](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Not started | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.03 | Speech | [Emotional speech](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Not started | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.04 | Speech | [Multilingual speech](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.05 | Speech | [Bengali speech](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | V7 local Tiny Swara F and M samples cover names, numbers, narration and dialogue. English uses a separate Piper segment. No listener ratings or regional claims. | C |
| VJ-08.06 | Speech | [English speech](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Verified | Portable English text to waveform • docs/screenshots/speech-dark.jpg and test_real | C |
| VJ-08.07 | Speech | [Mixed Bengali-English speech](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Verified | Two-pack Tiny Swara and Piper narration, cancellation, retry, history and selected WAV. See SPEECH_EVALUATION.md. | C |
| VJ-08.08 | Speech | [Context-aware speech generation](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Not started | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.09 | Speech | [Long-form narration](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | Incremental text preparation, original offsets and a seven-minute bilingual retry. Full book qualification pending. | C |
| VJ-08.10 | Speech | [Multi-speaker dialogue](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | Scripted turns. Mixed speech uses two distinct local voices. Regeneration replaces a turn in the project. | C |
| VJ-08.11 | Speech | [Streaming generation](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Not started | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.12 | Speech | [Batch generation](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | One partial original-voice batch per project. Reference recordings are excluded from reuse. | C |
| VJ-08.13 | Speech | [Voice selection](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.14 | Speech | [Voice preview](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | Existing original recordings of the requested voice. Missing files can be skipped. | C |
| VJ-08.15 | Speech | [Speaking speed](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | Piper and Tiny Swara. Six Swara rate renders in test_swara.py. No rate control for MMS or Auto. | C |
| VJ-08.16 | Speech | [Pitch control](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Verified | Seven relative pitch levels on original Tiny Swara F and M. Real output measured separately from speed. See test_bengali.py, BengaliSpeechReview.cs and SPEECH_EVALUATION.md. | C |
| VJ-08.17 | Speech | [Model-supported stability control](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Not started | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.18 | Speech | [Model-supported similarity control](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Not started | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.19 | Speech | [Style control](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Not started | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.20 | Speech | [Expressiveness control](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Not started | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.21 | Speech | [Emotion control](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Not started | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.22 | Speech | [Pronunciation dictionaries](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | Ordered, case-insensitive text replacements. No phoneme or contextual rules. | C |
| VJ-08.23 | Speech | [Custom pronunciation](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.24 | Speech | [Phoneme support](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Not started | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.25 | Speech | [Text normalization](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | Valid ISO dates, unambiguous day-first slash dates and clock times for Bengali. Context is limited. See SPEECH_EVALUATION.md. | C |
| VJ-08.26 | Speech | [Number normalization](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | Bengali grouped integers up to nine digits, decimals, percent, taka and poisha. Phone and code heuristics need review. | C |
| VJ-08.27 | Speech | [Abbreviation handling](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | Selected Bengali names, titles, number marker, metric units and English Dr. No context disambiguation. | C |
| VJ-08.28 | Speech | [Natural pauses](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | Configurable silence between sentences. Model prosody and perceived rhythm need listening tests. | C |
| VJ-08.29 | Speech | [Emphasis](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Not started | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.30 | Speech | [Nonverbal expressions where supported](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Not started | English and Bengali. No emotional conditioning. MMS noncommercial only. | C |
| VJ-08.31 | Speech | [Selective regeneration](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Verified | PassageRetryTests.cs, PassageInsert.cs, AudioRecoveryTests.cs, BengaliSpeechReview.cs and docs/SPEECH_EVALUATION.md | C |
| VJ-08.32 | Speech | [Segment regeneration](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | Scripted turns. Mixed speech uses two distinct local voices. Regeneration replaces a turn in the project. | C |
| VJ-08.33 | Speech | [Generation history](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | Select from 100 recent local takes. Destructive deletion remains untested. | C |
| VJ-08.34 | Speech | [Audio comparison](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Verified | TakePairTests.cs, TakeReview.cs, BengaliSpeechReview.cs and docs/SPEECH_EVALUATION.md | C |
| VJ-08.35 | Speech | [Waveform preview](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Verified | Waveform of actual generated speech • docs/screenshots/speech-dark.jpg | C |
| VJ-08.36 | Speech | [Audio quality analysis](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Partially supported | Local PCM checks, signal measurements and decoder errors. No perceptual quality scoring. | C |
| VJ-08.37 | Speech | [WAV export](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Verified | Media.cs, AudioRecoveryTests.cs, BengaliSpeechReview.cs, scripts/verify_speech_audio.py and docs/SPEECH_EVALUATION.md | C |
| VJ-08.38 | Speech | [MP3 export](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Verified | Media.cs, AudioRecoveryTests.cs, BengaliSpeechReview.cs, scripts/verify_speech_audio.py and docs/SPEECH_EVALUATION.md | C |
| VJ-08.39 | Speech | [FLAC export](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Verified | Media.cs, AudioRecoveryTests.cs, BengaliSpeechReview.cs, scripts/verify_speech_audio.py and docs/SPEECH_EVALUATION.md | C |
| VJ-08.40 | Speech | [OGG export](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Verified | Media.cs, AudioRecoveryTests.cs, BengaliSpeechReview.cs, scripts/verify_speech_audio.py and docs/SPEECH_EVALUATION.md | C |
| VJ-08.41 | Speech | [Additional appropriate formats](https://elevenlabs.io/docs/overview/capabilities/text-to-speech) | Verified | Lossless AIFF PCM and ALAC M4A. Native Windows picker and decoded WAV comparisons for both formats. See AudioRecoveryTests.cs and SPEECH_EVALUATION.md. | C |
| VJ-09.01 | Voices | [Instant Voice Cloning](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | OpenVoice V2 converted Tiny Swara, Piper and mixed speech with two synthetic references. Human speaker match and pronunciation review remain open. | X |
| VJ-09.02 | Voices | [Professional Voice Cloning](https://elevenlabs.io/docs/overview/capabilities/voices) | Not started | Reference timbre only, similarity needs listening tests | D |
| VJ-09.03 | Voices | [Genuine voice model training](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | Multi-take decoder adaptation and held-out audio diagnostics. No human voice similarity score. See Training.md. | D |
| VJ-09.04 | Voices | [Model fine-tuning](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | Reference timbre only, similarity needs listening tests | D |
| VJ-09.05 | Voices | [Text-to-voice design](https://elevenlabs.io/docs/overview/capabilities/voices) | Not started | Voice design can render a reading with an existing narrator. Character notes cannot generate a new voice. | Y |
| VJ-09.06 | Voices | [Voice profile creation](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | Protected reference profile and preview reloaded after a cold restart. No training or identity validation. | B |
| VJ-09.07 | Voices | [Voice mixing where supported](https://elevenlabs.io/docs/overview/capabilities/voices) | Not started | Reference timbre only, similarity needs listening tests | B |
| VJ-09.08 | Voices | [Voice comparison](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | Original and generated audio both advanced on the muted native device. No blind comparison or speaker-similarity rating. | B |
| VJ-09.09 | Voices | [Voice preview](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | A saved protected preview reopened on Windows. Withdrawal denied reuse. No perceptual assessment. | B |
| VJ-09.10 | Voices | [Voice quality evaluation](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | Measured near-full counts, duration and four Bengali machine readbacks. Listener review remains necessary. | B |
| VJ-09.11 | Voices | [Voice similarity evaluation](https://elevenlabs.io/docs/overview/capabilities/voices) | Not started | Reference timbre only, similarity needs listening tests | B |
| VJ-09.12 | Voices | [Voice library](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | Native library and My voices expose linked profiles. No cloud service or shared library. | B |
| VJ-09.13 | Voices | [Voice categories](https://elevenlabs.io/docs/overview/capabilities/voices) | Not started | Reference timbre only, similarity needs listening tests | B |
| VJ-09.14 | Voices | [Voice search](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | Reference timbre only, similarity needs listening tests | B |
| VJ-09.15 | Voices | [Voice favorites](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | Local favorite persistence and ordering on conditioned profiles only. No synchronization. | B |
| VJ-09.16 | Voices | [Voice tagging](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | Free-text tags included in protected profiles. No managed taxonomy or tag filters. | B |
| VJ-09.17 | Voices | [Voice import](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | Reference timbre only, similarity needs listening tests | B |
| VJ-09.18 | Voices | [Voice export](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | Reference timbre only, similarity needs listening tests | B |
| VJ-09.19 | Voices | [Voice backup](https://elevenlabs.io/docs/overview/capabilities/voices) | Not started | Reference timbre only, similarity needs listening tests | B |
| VJ-09.20 | Voices | [Consent-based voice sharing](https://elevenlabs.io/docs/overview/capabilities/voices) | Not started | Reference timbre only, similarity needs listening tests | B |
| VJ-09.21 | Voices | [Voice profile editing](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | Version-checked name, description and favorite changes. A changed source requires a fresh preview. | B |
| VJ-09.22 | Voices | [Voice metadata management](https://elevenlabs.io/docs/overview/capabilities/voices) | Partially supported | DPAPI profile metadata includes tags, variety, model and source revision. No external profile interchange. | B |
| VJ-10.01 | Training | [Guided microphone recording](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Private staging uses the existing capture device. Live microphone and interruption during capture remain untested. | D |
| VJ-10.02 | Training | [Audio file import](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Two private WAV copies imported together. Windows picker added another fixture on restart. Other formats and physical drop remain unqualified. | D |
| VJ-10.03 | Training | [Recording scripts](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.04 | Training | [Bengali recording scripts](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.05 | Training | [English recording scripts](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.06 | Training | [Multilingual recording scripts](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.07 | Training | [Dataset creation](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | V8 five-step local save, Bengali draft restart and independent purposes. Permission is local attestation only. No training integration. | D |
| VJ-10.08 | Training | [Dataset organization](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Search, filters, sorting, shared copies, revisions and archive on isolated SQLite. Large collections and multi-device restore remain open. | D |
| VJ-10.09 | Training | [Automatic transcription](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.10 | Training | [Audio segmentation](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.11 | Training | [Silence detection](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Quiet proportion from 50 ms PCM windows. No speech detector or noise estimate. | D |
| VJ-10.12 | Training | [Noise detection](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Not started | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.13 | Training | [Clipping detection](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Input and rendered-window checks plus near-full sample counts on private PCM. No intersample peak detection. | D |
| VJ-10.14 | Training | [Audio quality scoring](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Not started | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.15 | Training | [Duplicate detection](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Batch rollback on matching normalized PCM in a dataset. No perceptual or cross-dataset speaker matching. | D |
| VJ-10.16 | Training | [Dataset cleaning](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Private remove, replace and exact sample recovery with revision retention. No automatic noise removal. | D |
| VJ-10.17 | Training | [Dataset validation](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Integrity, permission, RMS, quiet windows, near-full samples and optional duration and count checks. No identity or speech certification. | D |
| VJ-10.18 | Training | [Training configuration](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Native training configuration selects personal references and requires a separate purpose confirmation. No transfer of dataset grants. | D |
| VJ-10.19 | Training | [Automatic training recommendations](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Not started | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.20 | Training | [Beginner training mode](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.21 | Training | [Advanced training mode](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.22 | Training | [GPU detection](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Verified | Hardware.Detect, ONNX profile and CUDA training on GTX 1650. See Acceleration.md | D |
| VJ-10.23 | Training | [VRAM monitoring](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | NVIDIA free VRAM snapshot on refresh and CUDA allocation checks. No continuous chart. | D |
| VJ-10.24 | Training | [RAM monitoring](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Not started | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.25 | Training | [Real training progress](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Local worker reports epoch progress. Final state observed in an isolated desktop run. | D |
| VJ-10.26 | Training | [Training loss visualization](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Current checkpoint held-out validation metrics and recent loss bars. No speaker similarity rating. | D |
| VJ-10.27 | Training | [Estimated remaining time](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.28 | Training | [Training logs](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.29 | Training | [Training checkpoints](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Single-epoch synthetic Bengali checkpoint read back by the desktop. Separate CPU tests exercised resume and previous weights. | D |
| VJ-10.30 | Training | [Pause and resume where supported](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.31 | Training | [Training cancellation](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.32 | Training | [Failed training recovery](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.33 | Training | [Model evaluation](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Per-epoch held-out loss, peak and quiet windows verified on synthetic CPU and CUDA runs. Listener evaluation outstanding. | D |
| VJ-10.34 | Training | [Reference comparison](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Bengali reference and trained outputs on one script from the same conditioning profile. No listening scores. | D |
| VJ-10.35 | Training | [Test sentence generation](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | Generated both comparison clips without changing the trained playback preference. No real speaker evaluation. | D |
| VJ-10.36 | Training | [Trained model version management](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | One backup with matching reports and takes across two swaps and a restart. No multi-version archive or reconstruction of missing legacy reports. See Training.md. | D |
| VJ-10.37 | Training | [Trained model export](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-10.38 | Training | [Local model backup](https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/professional-voice-cloning) | Partially supported | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md | D |
| VJ-11.01 | Audio processing | [Speech-to-speech conversion](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Converted a synthetic Bengali recording with an authorized synthetic reference. No identity score. | E |
| VJ-11.02 | Audio processing | [Voice Changer](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Separate Voice changer with explicit confirmation. Actual ONNX conversion through the desktop service. No live streaming. | E |
| VJ-11.03 | Audio processing | [Voice Isolator](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | Mono offline output | F |
| VJ-11.04 | Audio processing | [Voice conversion](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | E |
| VJ-11.05 | Audio processing | [Background noise removal](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Stationary noise in local mono PCM. No speaker extraction or music separation. | F |
| VJ-11.06 | Audio processing | [Vocal separation](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | Mono offline output | F |
| VJ-11.07 | Audio processing | [Instrumental separation](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | Mono offline output | F |
| VJ-11.08 | Audio processing | [Background audio separation](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | Mono offline output | F |
| VJ-11.09 | Audio processing | [Audio enhancement](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.10 | Audio processing | [Voice restoration](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | Mono offline output | F |
| VJ-11.11 | Audio processing | [Audio repair where supported](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | Mono offline output | F |
| VJ-11.12 | Audio processing | [Loudness normalization](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.13 | Audio processing | [Equalization](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.14 | Audio processing | [Compression](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.15 | Audio processing | [Limiting](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.16 | Audio processing | [Reverb](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | Mono offline output | F |
| VJ-11.17 | Audio processing | [Audio effects](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.18 | Audio processing | [Pitch shifting](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.19 | Audio processing | [Time stretching](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.20 | Audio processing | [Silence removal](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.21 | Audio processing | [Audio trimming](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.22 | Audio processing | [Audio splitting](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | Mono offline output | F |
| VJ-11.23 | Audio processing | [Audio merging](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.24 | Audio processing | [Fade in](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.25 | Audio processing | [Fade out](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.26 | Audio processing | [Audio format conversion](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.27 | Audio processing | [Sample rate conversion](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.28 | Audio processing | [Channel conversion](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | Mono offline output | F |
| VJ-11.29 | Audio processing | [Real-time voice conversion where supported](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | Mono offline output | F |
| VJ-12.01 | Recognition | [Multilingual transcription](https://elevenlabs.io/docs/overview/capabilities/speech-to-text) | Partially supported | Segment accuracy varies, no speaker model | G |
| VJ-12.02 | Recognition | [Bengali transcription](https://elevenlabs.io/docs/overview/capabilities/speech-to-text) | Partially supported | Bengali phrase segments use sustained pauses. Sentence and word boundaries are approximate. | G |
| VJ-12.03 | Recognition | [English transcription](https://elevenlabs.io/docs/overview/capabilities/speech-to-text) | Verified | Tools on English test clip • docs/screenshots/transcript.jpg and test_real | G |
| VJ-12.04 | Recognition | [Mixed-language transcription](https://elevenlabs.io/docs/overview/capabilities/speech-to-text) | Partially supported | Four word edits in one nine-word mixed clip. See SPEECH_EVALUATION.md | G |
| VJ-12.05 | Recognition | [Automatic language detection](https://elevenlabs.io/docs/overview/capabilities/speech-to-text) | Partially supported | Segment accuracy varies, no speaker model | G |
| VJ-12.06 | Recognition | [Real-time transcription](https://elevenlabs.io/docs/overview/capabilities/speech-to-text) | Not started | Segment accuracy varies, no speaker model | G |
| VJ-12.07 | Recognition | [Word-level timestamps](https://elevenlabs.io/docs/overview/capabilities/speech-to-text) | Verified | Observed Bengali word starts with native navigation, splitting and local JSON export. See recognition.py, CaptionTests.cs and SPEECH_EVALUATION.md. | G |
| VJ-12.08 | Recognition | [Sentence-level timestamps](https://elevenlabs.io/docs/overview/capabilities/speech-to-text) | Partially supported | Bengali phrase segments use sustained pauses. Sentence and word boundaries are approximate. | G |
| VJ-12.09 | Recognition | [Speaker diarization](https://elevenlabs.io/docs/overview/capabilities/speech-to-text) | Not started | Segment accuracy varies, no speaker model | G |
| VJ-12.10 | Recognition | [Speaker labeling](https://elevenlabs.io/docs/eleven-creative/playground/speech-to-text) | Partially supported | Manual per-cue speaker labels and local assignment. Automatic diarization remains open. | G |
| VJ-12.11 | Recognition | [Audio event detection where supported](https://elevenlabs.io/docs/overview/capabilities/speech-to-text) | Not started | Segment accuracy varies, no speaker model | G |
| VJ-12.12 | Recognition | [Transcript editing](https://elevenlabs.io/docs/eleven-creative/playground/speech-to-text) | Partially supported | Timed editor, bilingual multiline autosave, split, merge and undo. Keyboard focus tested. Narrator pending. | AE |
| VJ-12.13 | Recognition | [Transcript search](https://elevenlabs.io/docs/eleven-creative/playground/speech-to-text) | Partially supported | Case-insensitive cue and label search. Single local track only. | AE |
| VJ-12.14 | Recognition | [Subtitle generation](https://elevenlabs.io/docs/overview/capabilities/speech-to-text) | Partially supported | Segment accuracy varies, no speaker model | H |
| VJ-12.15 | Recognition | [Subtitle alignment](https://elevenlabs.io/docs/eleven-creative/playground/speech-to-text) | Partially supported | Bengali phrase segments use sustained pauses. Sentence and word boundaries are approximate. | H |
| VJ-12.16 | Recognition | [Transcript correction](https://elevenlabs.io/docs/eleven-creative/playground/speech-to-text) | Partially supported | Local replacement and multiline corrections. No language model correction. | AE |
| VJ-12.17 | Recognition | [Batch transcription](https://elevenlabs.io/docs/eleven-creative/playground/speech-to-text) | Partially supported | Two synthetic Bengali clips processed in sequence. Existing saved tracks are skipped. No asynchronous queue resume. | G |
| VJ-12.18 | Recognition | [SRT export](https://elevenlabs.io/docs/eleven-creative/playground/speech-to-text) | Verified | Local UTF-8 SubRip export from edited cues. Multiline Bengali, timing, cancellation, locked destination and Windows round trip. CaptionTests.cs. | H |
| VJ-12.19 | Recognition | [VTT export](https://elevenlabs.io/docs/eleven-creative/playground/speech-to-text) | Verified | Plain WebVTT export with escaped text, millisecond timing and native round trip. CaptionTests.cs. Styling excluded. | H |
| VJ-12.20 | Recognition | [TXT export](https://elevenlabs.io/docs/eleven-creative/playground/speech-to-text) | Verified | UTF-8 plain text in cue order, multiline Bengali and English, exact output assertion in CaptionTests.cs. No timing in text. | G |
| VJ-12.21 | Recognition | [JSON export](https://elevenlabs.io/docs/eleven-creative/playground/speech-to-text) | Verified | Timed JSON with speaker labels, local IDs excluded. CaptionTests.cs and native round trip. No external schema compatibility. | G |
| VJ-12.22 | Recognition | [Additional supported formats](https://elevenlabs.io/docs/overview/capabilities/speech-to-text) | Not started | Segment accuracy varies, no speaker model | G |
| VJ-12.23 | Recognition | [Recognition keyterm prompting](https://elevenlabs.io/docs/eleven-creative/playground/speech-to-text) | Not started | Public recognition guide documents vocabulary biasing. No verified local decoder integration. | G |
| VJ-13.01 | Dubbing | [Automatic audio dubbing](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Partially supported | English translation, audio export, drift possible | N |
| VJ-13.02 | Dubbing | [Automatic video dubbing](https://elevenlabs.io/docs/eleven-creative/products/dubbing/dubbing-studio) | Partially supported | Extract audio, render a timed dub and select it in Video Studio. Manual handoff. No automatic translation acceptance. | N |
| VJ-13.03 | Dubbing | [Professional dubbing studio](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Not started | English translation, audio export, drift possible | N |
| VJ-13.04 | Dubbing | [Speaker detection](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Not started | English translation, audio export, drift possible | N |
| VJ-13.05 | Dubbing | [Speaker identification](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Not started | English translation, audio export, drift possible | N |
| VJ-13.06 | Dubbing | [Speaker-specific voice assignment](https://elevenlabs.io/docs/eleven-creative/products/dubbing/dubbing-studio) | Partially supported | Per-cue authorized reference assignment stored locally. No speaker inference. | N |
| VJ-13.07 | Dubbing | [Multilingual translation](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Partially supported | English translation, audio export, drift possible | N |
| VJ-13.08 | Dubbing | [Bengali translation](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Not started | English translation, audio export, drift possible | N |
| VJ-13.09 | Dubbing | [English translation](https://elevenlabs.io/docs/eleven-creative/products/dubbing/dubbing-studio) | Partially supported | Whisper Tiny returned unrelated English for one synthetic Bengali sentence. Preserve and check the original. | N |
| VJ-13.10 | Dubbing | [Voice identity preservation](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Partially supported | English translation, audio export, drift possible | N |
| VJ-13.11 | Dubbing | [Timing preservation](https://elevenlabs.io/docs/eleven-creative/products/dubbing/dubbing-studio) | Partially supported | Two-cue Bengali and mixed dubs retained all 202,450 frames and silent regions. No perceptual sync score. | N |
| VJ-13.12 | Dubbing | [Emotion preservation where supported](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Not started | English translation, audio export, drift possible | N |
| VJ-13.13 | Dubbing | [Background audio preservation](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Not started | English translation, audio export, drift possible | N |
| VJ-13.14 | Dubbing | [Original audio comparison](https://elevenlabs.io/docs/eleven-creative/products/dubbing/dubbing-studio) | Verified | CuePlaybackTests.cs, DubLine.cs, SpeechDubReview.cs and docs/SPEECH_EVALUATION.md | N |
| VJ-13.15 | Dubbing | [Transcript editing](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Partially supported | English translation, audio export, drift possible | N |
| VJ-13.16 | Dubbing | [Translation editing](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Partially supported | English translation, audio export, drift possible | N |
| VJ-13.17 | Dubbing | [Segment regeneration](https://elevenlabs.io/docs/eleven-creative/products/dubbing/dubbing-studio) | Verified | DubLine.cs, VoiceProduction.cs, SpeechDubReview.cs, scripts/verify_speech_audio.py and docs/SPEECH_EVALUATION.md | N |
| VJ-13.18 | Dubbing | [Timeline synchronization](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Partially supported | English translation, audio export, drift possible | N |
| VJ-13.19 | Dubbing | [Subtitle generation](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Partially supported | English translation, audio export, drift possible | N |
| VJ-13.20 | Dubbing | [Subtitle editing](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Partially supported | English translation, audio export, drift possible | N |
| VJ-13.21 | Dubbing | [Multiple language versions](https://elevenlabs.io/docs/eleven-creative/products/dubbing/dubbing-studio) | Partially supported | Original and English subtitle streams survived extraction from both local video containers. No additional translated audio versions. | N |
| VJ-13.22 | Dubbing | [Audio export](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Partially supported | Selected local mono dub at 22,050 Hz. WAV, FLAC, MP3 and OGG. | N |
| VJ-13.23 | Dubbing | [Video export](https://elevenlabs.io/docs/eleven-creative/products/dubbing/dubbing-studio) | Partially supported | Selected Bengali dub and optional original and English text exported as MP4 and MKV. 130 synthetic frames unchanged. One tested source codec. No lip sync. | N |
| VJ-13.24 | Dubbing | [Lip synchronization](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Not started | English translation, audio export, drift possible | N |
| VJ-13.25 | Dubbing | [Singing voice localization where technically and legally supported](https://elevenlabs.io/docs/overview/capabilities/dubbing) | Not started | English translation, audio export, drift possible | N |
| VJ-14.01 | Music | [Text-to-music](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.02 | Music | [Instrumental generation](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.03 | Music | [Vocal music generation](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.04 | Music | [Lyrics-based generation](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.05 | Music | [Music continuation](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.06 | Music | [Music variations](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.07 | Music | [Music editing](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.08 | Music | [Genre control](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.09 | Music | [Mood control](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.10 | Music | [Tempo control where supported](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.11 | Music | [Duration control](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.12 | Music | [Instrument selection where supported](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.13 | Music | [Music preview](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.14 | Music | [Music asset library](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.15 | Music | [Music export](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-14.16 | Music | [Batch generation](https://elevenlabs.io/docs/overview/capabilities/music) | Not started | Need cleared music weights and memory benchmark | J |
| VJ-15.01 | Effects | [Text-to-sound generation](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | Not started | Free-text synthesis needs a licensed local model. The sound brief stores notes in the session only. | I |
| VJ-15.02 | Effects | [Environmental sounds](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | Partially supported | Procedural rain, wind and surf. No acoustic realism evaluation. | I |
| VJ-15.03 | Effects | [Cinematic sound effects](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | Partially supported | Generated a rising sweep and impact from oscillators and filtered noise. No prompt conditioning. | I |
| VJ-15.04 | Effects | [Background ambience](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | Partially supported | Three local ambience presets with adjustable duration. No scene interpretation. | I |
| VJ-15.05 | Effects | [Foley-style sound generation](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | Not started | Need licensed prompt-to-audio inference | I |
| VJ-15.06 | Effects | [Custom duration](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | Verified | Local effects duration from 0.25 to 30 seconds rounded to the nearest 22,050 Hz sample. Six patches in ProductionTests.cs and native four-second WAV export. | I |
| VJ-15.07 | Effects | [Seamless loops](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | Partially supported | Optional overlap blend on three ambience presets. Sample boundary checks only. Listening and gapless player playback pending. | I |
| VJ-15.08 | Effects | [Sound variations](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | Verified | Repeatable numbered variations in the current runtime. Six presets checked for identical same-seed and different alternate-seed PCM. No prompt interpretation. | I |
| VJ-15.09 | Effects | [Sound effects library](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | Partially supported | Local effects, import tags, name search and recall of synthesis settings. No remote catalog. | I |
| VJ-15.10 | Effects | [Sound effects editing](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | Partially supported | Opened selected effect for non-destructive Studio editing. No dedicated multichannel effects editor. | I |
| VJ-15.11 | Effects | [Sound effects preview](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | Partially supported | Native playback position advanced on a saved sound with output muted. No preview before saving. | I |
| VJ-15.12 | Effects | [Sound effects export](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | Partially supported | Selected local WAV export matched procedural PCM. Other formats and full picker sequence remain open. | I |
| VJ-16.01 | Images | [Text-to-image](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.02 | Images | [Image-to-image](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.03 | Images | [Reference image conditioning](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.04 | Images | [Prompt-based image editing](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.05 | Images | [Inpainting](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.06 | Images | [Outpainting](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.07 | Images | [Image upscaling](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.08 | Images | [Background removal](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.09 | Images | [Image variations](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.10 | Images | [Aspect ratio selection](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.11 | Images | [Resolution control](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.12 | Images | [Seed control](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.13 | Images | [Quality settings](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.14 | Images | [Model selection](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.15 | Images | [Batch image generation](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.16 | Images | [Image preview](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.17 | Images | [Image history](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.18 | Images | [Image asset management](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-16.19 | Images | [Image export](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need safe compatible image pipeline | K |
| VJ-17.01 | Video | [Text-to-video](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.02 | Video | [Image-to-video](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.03 | Video | [Video-to-video where supported](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.04 | Video | [Reference-based video generation](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.05 | Video | [Video editing](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.06 | Video | [Video extension](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.07 | Video | [Video upscaling](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.08 | Video | [Frame interpolation](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.09 | Video | [Camera motion controls where supported](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.10 | Video | [Motion controls where supported](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.11 | Video | [Video variations](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.12 | Video | [Duration control](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.13 | Video | [Resolution control](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.14 | Video | [Aspect ratio selection](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.15 | Video | [Audio-video synchronization](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.16 | Video | [Video preview](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.17 | Video | [Video history](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.18 | Video | [Video asset management](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-17.19 | Video | [Video export](https://elevenlabs.io/docs/overview/capabilities/image-video) | Not started | Need video generation backend and memory profile | L |
| VJ-18.01 | Avatars | [Talking avatars](https://elevenlabs.io/docs/overview/capabilities/image-video/avatars) | Not started | Need consent controls and verified animation model | M |
| VJ-18.02 | Avatars | [Image-based avatars](https://elevenlabs.io/docs/overview/capabilities/image-video/avatars) | Not started | Need consent controls and verified animation model | M |
| VJ-18.03 | Avatars | [Video-based avatars](https://elevenlabs.io/docs/overview/capabilities/image-video/avatars) | Not started | Need consent controls and verified animation model | M |
| VJ-18.04 | Avatars | [Audio-driven facial animation](https://elevenlabs.io/docs/overview/capabilities/image-video/avatars) | Not started | Need consent controls and verified animation model | M |
| VJ-18.05 | Avatars | [Lip synchronization](https://elevenlabs.io/docs/overview/capabilities/image-video/avatars) | Not started | Need consent controls and verified animation model | M |
| VJ-18.06 | Avatars | [Voice assignment](https://elevenlabs.io/docs/overview/capabilities/image-video/avatars) | Not started | Need consent controls and verified animation model | M |
| VJ-18.07 | Avatars | [Avatar customization where supported](https://elevenlabs.io/docs/overview/capabilities/image-video/avatars) | Not started | Need consent controls and verified animation model | M |
| VJ-18.08 | Avatars | [Avatar preview](https://elevenlabs.io/docs/overview/capabilities/image-video/avatars) | Not started | Need consent controls and verified animation model | M |
| VJ-18.09 | Avatars | [Audio synchronization](https://elevenlabs.io/docs/overview/capabilities/image-video/avatars) | Not started | Need consent controls and verified animation model | M |
| VJ-18.10 | Avatars | [Video export](https://elevenlabs.io/docs/overview/capabilities/image-video/avatars) | Not started | Need consent controls and verified animation model | M |
| VJ-19.01 | Studio | [Multi-track timeline](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Named local mixes survive reopening independently. No video tracks. | P |
| VJ-19.02 | Studio | [Audio tracks](https://elevenlabs.io/docs/eleven-creative/products/studio) | Verified | Added local track and rendered a mix • docs/screenshots/timeline-light.jpg and MixWithOffset | P |
| VJ-19.03 | Studio | [Video tracks](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | One source video stream with external audio replacement. No multi-clip video timeline. | P |
| VJ-19.04 | Studio | [Image tracks](https://elevenlabs.io/docs/eleven-creative/products/studio) | Not started | Independent local mixes, mono audio only | P |
| VJ-19.05 | Studio | [Music tracks](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Select music-tagged assets and mix at an offset with independent gain. Checked with a pitched chime. No tempo grid or stems. | P |
| VJ-19.06 | Studio | [Sound effect tracks](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Sound effects filter and named tracks. Verified a procedural effect mix and selected WAV export. No surround or bus effects. | P |
| VJ-19.07 | Studio | [Caption tracks](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Optional original and English tracks follow sample-aligned trim, split and offset. Voice IDs excluded. Two selectable text streams checked in both video formats. No visual subtitle lane. | P |
| VJ-19.08 | Studio | [Text overlays](https://elevenlabs.io/docs/eleven-creative/products/studio) | Not started | Independent local mixes, mono audio only | P |
| VJ-19.09 | Studio | [Waveform visualization](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.10 | Studio | [Timeline zoom](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.11 | Studio | [Timeline navigation](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.12 | Studio | [Drag-and-drop media](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.13 | Studio | [Clip selection](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.14 | Studio | [Clip editing](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.15 | Studio | [Trim](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Non-destructive offsets and trim lengths checked against PCM in ProductionTests.cs. | P |
| VJ-19.16 | Studio | [Split](https://elevenlabs.io/docs/eleven-creative/products/studio) | Verified | Unlocked mono clip split at the nearest 22,050 Hz sample outside fades. Source, timing, gain and rendered PCM retained through undo, redo and reopen. ProductionTests.cs and Windows timeline run. | P |
| VJ-19.17 | Studio | [Merge](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Join adjoining sections of the same take with matching settings. Verified identical PCM. Other sources require mix rendering. | P |
| VJ-19.18 | Studio | [Crop](https://elevenlabs.io/docs/eleven-creative/products/studio) | Verified | Sample-accurate crop from a recognized word range or an Audio Studio selection into a new recording. See AudioCrop.cs, AudioRecoveryTests.cs and SPEECH_EVALUATION.md. | P |
| VJ-19.19 | Studio | [Track volume](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.20 | Studio | [Mute](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.21 | Studio | [Solo](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.22 | Studio | [Track locking](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Lock protects timeline controls. No multi-user editing. | P |
| VJ-19.23 | Studio | [Fade in](https://elevenlabs.io/docs/eleven-creative/products/studio) | Verified | Independent linear fade-in on mono audio. All samples checked for four envelope cases including split and native range edits in ProductionTests.cs and WINDOWS_VALIDATION.md. | P |
| VJ-19.24 | Studio | [Fade out](https://elevenlabs.io/docs/eleven-creative/products/studio) | Verified | Independent linear fade-out on mono audio. Sample comparison through the final frame, split, join and separate Windows controls. ProductionTests.cs and WINDOWS_VALIDATION.md. | P |
| VJ-19.25 | Studio | [Audio effects](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.26 | Studio | [Video transitions](https://elevenlabs.io/docs/eleven-creative/products/studio) | Not started | Independent local mixes, mono audio only | P |
| VJ-19.27 | Studio | [Volume automation](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Source-anchored linear adjustment across the saved clip. Exact PCM through split, undo, join and reopen. No multi-point editor. | P |
| VJ-19.28 | Studio | [Script editor](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.29 | Studio | [Voice assignment](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.30 | Studio | [Pronunciation management](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.31 | Studio | [Caption styling](https://elevenlabs.io/docs/eleven-creative/products/studio) | Not started | Independent local mixes, mono audio only | P |
| VJ-19.32 | Studio | [Media preview](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.33 | Studio | [Media library](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.34 | Studio | [Project templates](https://elevenlabs.io/docs/eleven-creative/products/studio) | Not started | Independent local mixes, mono audio only | S |
| VJ-19.35 | Studio | [Non-destructive editing](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.36 | Studio | [Undo](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Invoked Undo for split and join in the native Timeline. History stays within the active project. | P |
| VJ-19.37 | Studio | [Redo](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Invoked Redo for split and join. History is session-only. | P |
| VJ-19.38 | Studio | [Autosave](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.39 | Studio | [Crash recovery](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | One previous named mix stored with the current edit. Reopen and recover as a separate copy. No physical crash or full library recovery test. | P |
| VJ-19.40 | Studio | [Selective regeneration](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.41 | Studio | [Background rendering](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.42 | Studio | [Project rendering](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.43 | Studio | [Audio export](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Independent local mixes, mono audio only | P |
| VJ-19.44 | Studio | [Video export](https://elevenlabs.io/docs/eleven-creative/products/studio) | Partially supported | Video Studio exported MP4 with AAC and mov_text and MKV with PCM and SubRip. Checked decoded words and times. Other inputs and hardware players unqualified. | P |
| VJ-20.01 | Books and podcasts | [Document import](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Named books and scripted episodes. No automated scriptwriting. | O |
| VJ-20.02 | Books and podcasts | [TXT import](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Named books and scripted episodes. No automated scriptwriting. | O |
| VJ-20.03 | Books and podcasts | [PDF import where supported](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Not started | Named books and scripted episodes. No automated scriptwriting. | O |
| VJ-20.04 | Books and podcasts | [DOCX import](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Named books and scripted episodes. No automated scriptwriting. | O |
| VJ-20.05 | Books and podcasts | [EPUB import where supported](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Named books and scripted episodes. No automated scriptwriting. | O |
| VJ-20.06 | Books and podcasts | [Chapter management](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Local chapter and turn assembly. No distribution service or embedded chapter markers. | O |
| VJ-20.07 | Books and podcasts | [Long-form narration](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Local chapter and turn assembly. No distribution service or embedded chapter markers. | O |
| VJ-20.08 | Books and podcasts | [Multiple character voices](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Named books and scripted episodes. No automated scriptwriting. | O |
| VJ-20.09 | Books and podcasts | [Narrator selection](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Named books and scripted episodes. No automated scriptwriting. | O |
| VJ-20.10 | Books and podcasts | [Paragraph-level voice assignment](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | One narrator per script turn or chapter. No inline direction tags. | O |
| VJ-20.11 | Books and podcasts | [Paragraph locking](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Chapters and scripted turns only. No automatic speaker identification or paragraph splitting. | O |
| VJ-20.12 | Books and podcasts | [Pronunciation management](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Named books and scripted episodes. No automated scriptwriting. | O |
| VJ-20.13 | Books and podcasts | [Selective regeneration](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Local chapter and turn assembly. No distribution service or embedded chapter markers. | O |
| VJ-20.14 | Books and podcasts | [Automatic quality checks](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Signal checks only. No transcript alignment or pronunciation score. | O |
| VJ-20.15 | Books and podcasts | [Failed segment recovery](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Chapters and scripted turns only. No automatic speaker identification or paragraph splitting. | O |
| VJ-20.16 | Books and podcasts | [Actor-guided speech delivery](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Not started | Named books and scripted episodes. No automated scriptwriting. | O |
| VJ-20.17 | Books and podcasts | [AI podcast script generation](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Not started | Named books and scripted episodes. No automated scriptwriting. | O |
| VJ-20.18 | Books and podcasts | [Multi-speaker podcasts](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Chapters and scripted turns only. No automatic speaker identification or paragraph splitting. | O |
| VJ-20.19 | Books and podcasts | [Document-to-podcast](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Partially supported | Import lines with speaker names from a script. No AI summary or dialogue generation. | O |
| VJ-20.20 | Books and podcasts | [Chapter export](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Verified | Numbered WAV files after chapter reordering. Windows folder picker and independent PCM checks. See SectionFile.cs and SPEECH_EVALUATION.md. | O |
| VJ-20.21 | Books and podcasts | [Complete audiobook export](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Verified | Reordered book reopened after restart and book switch. Windows FLAC export matched all 279,741 samples. See SPEECH_EVALUATION.md and DialogueReview.cs. | O |
| VJ-20.22 | Books and podcasts | [Complete podcast export](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) | Verified | Three-turn episode reopened after restart. Windows WAV export matched all 184,689 samples. See SPEECH_EVALUATION.md and DialogueReview.cs. | O |
| VJ-21.01 | Performance | [Microphone performance recording](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | No explicit performance controller | E |
| VJ-21.02 | Performance | [Reference performance import](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | No explicit performance controller | E |
| VJ-21.03 | Performance | [Speech delivery guidance](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | No explicit performance controller | E |
| VJ-21.04 | Performance | [Timing preservation](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Partially supported | No explicit performance controller | E |
| VJ-21.05 | Performance | [Emphasis preservation](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | No explicit performance controller | E |
| VJ-21.06 | Performance | [Emotion preservation where supported](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | No explicit performance controller | E |
| VJ-21.07 | Performance | [Speaking style preservation where supported](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | No explicit performance controller | E |
| VJ-21.08 | Performance | [Original and generated performance comparison](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | No explicit performance controller | E |
| VJ-21.09 | Performance | [Individual segment regeneration](https://elevenlabs.io/docs/overview/capabilities/voice-changer) | Not started | No explicit performance controller | E |
| VJ-22.01 | Flows | [Infinite canvas](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.02 | Flows | [Drag-and-drop nodes](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.03 | Flows | [Typed input and output ports](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.04 | Flows | [Node connections](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.05 | Flows | [Compatible node suggestions](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.06 | Flows | [Zoom](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.07 | Flows | [Pan](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.08 | Flows | [Node grouping](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.09 | Flows | [Reusable subgraphs](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.10 | Flows | [Workflow validation](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.11 | Flows | [Dependency graph execution](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.12 | Flows | [Conditional execution](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.13 | Flows | [Batch execution](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.14 | Flows | [Parallel execution](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.15 | Flows | [Intermediate result caching](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.16 | Flows | [Partial regeneration](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.17 | Flows | [Selective downstream execution](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.18 | Flows | [Background jobs](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.19 | Flows | [Execution history](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.20 | Flows | [Error recovery](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.21 | Flows | [Workflow templates](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.22 | Flows | [Workflow import](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.23 | Flows | [Workflow export](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.24 | Flows | [Text](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.25 | Flows | [Local language models](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.26 | Flows | [Text to speech](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.27 | Flows | [Voice cloning](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.28 | Flows | [Voice conversion](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.29 | Flows | [Transcription](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.30 | Flows | [Translation](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.31 | Flows | [Dubbing](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.32 | Flows | [Audio processing](https://elevenlabs.io/docs/eleven-creative/products/flows) | Partially supported | One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache. | Q |
| VJ-22.33 | Flows | [Music](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.34 | Flows | [Sound effects](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.35 | Flows | [Image generation](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.36 | Flows | [Video generation](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.37 | Flows | [Avatars](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.38 | Flows | [Lip synchronization](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.39 | Flows | [Media import](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.40 | Flows | [Media composition](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-22.41 | Flows | [Media export](https://elevenlabs.io/docs/eleven-creative/products/flows) | Not started | Need graph editor, execution isolation and caching | Q |
| VJ-23.01 | Producer | [Understand creative briefs](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.02 | Producer | [Generate scripts](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.03 | Producer | [Plan projects](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.04 | Producer | [Select compatible local AI models](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.05 | Producer | [Estimate hardware requirements](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.06 | Producer | [Construct workflows](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.07 | Producer | [Generate voiceovers](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.08 | Producer | [Generate music](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.09 | Producer | [Generate sound effects](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.10 | Producer | [Generate images](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.11 | Producer | [Generate videos](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.12 | Producer | [Generate captions](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.13 | Producer | [Assemble media](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.14 | Producer | [Modify existing projects](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.15 | Producer | [Regenerate individual assets](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.16 | Producer | [Explain failures](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.17 | Producer | [Suggest alternative models](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-23.18 | Producer | [Manage production steps](https://elevenlabs.io/docs/eleven-creative/overview) | Not started | Local planning model and safe tools absent | R |
| VJ-24.01 | Agents | [Agent creation](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.02 | Agents | [Agent configuration](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.03 | Agents | [System prompt configuration](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.04 | Agents | [Voice selection](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.05 | Agents | [Real-time speech recognition](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.06 | Agents | [Local language model integration](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.07 | Agents | [Streaming speech synthesis](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.08 | Agents | [Voice activity detection](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.09 | Agents | [Turn detection](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.10 | Agents | [Interruption handling](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.11 | Agents | [Conversation memory](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.12 | Agents | [Knowledge bases](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.13 | Agents | [Local document retrieval](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.14 | Agents | [Retrieval-augmented generation](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.15 | Agents | [Tool calling](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.16 | Agents | [Agent workflows](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.17 | Agents | [Structured outputs](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.18 | Agents | [Conversation transcripts](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.19 | Agents | [Testing playground](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.20 | Agents | [Evaluation scenarios](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.21 | Agents | [Agent analytics](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.22 | Agents | [Agent import](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.23 | Agents | [Agent export](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.24 | Agents | [Local WebSocket API](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-24.25 | Agents | [Optional self-hosted communication integrations](https://elevenlabs.io/docs/eleven-agents/overview) | Not started | No local conversational runtime or telephony | Z |
| VJ-25.01 | Library | [Central asset library](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | V6 local audio list and grid. Private references are separate. No image or video library. | T |
| VJ-25.02 | Library | [Project management](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | V7 mixed Bengali script and selected audio reopened after restart. Duplicate links protected shared media. See WINDOWS_VALIDATION.md. | T |
| VJ-25.03 | Library | [Project folders](https://elevenlabs.io/docs/overview/administration/assets) | Not started | Local audio entries only | T |
| VJ-25.04 | Library | [Media search](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | Local title and script search. Bengali name lookup verified in V6. | T |
| VJ-25.05 | Library | [Filtering](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | Local type filters and sort. Imported audio filter exercised in V6. | T |
| VJ-25.06 | Library | [Tags](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | Flat collections only. No file moves or multiple labels. | T |
| VJ-25.07 | Library | [Categories](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | Local audio categories. Music and effects are user classifications only. | T |
| VJ-25.08 | Library | [Favorites](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | Local project, tool and template stars. No synchronization. | T |
| VJ-25.09 | Library | [Audio previews](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | V6 shared player, measured waveform and muted seek position. No listening score. | T |
| VJ-25.10 | Library | [Image previews](https://elevenlabs.io/docs/overview/administration/assets) | Not started | Local audio entries only | T |
| VJ-25.11 | Library | [Video previews](https://elevenlabs.io/docs/overview/administration/assets) | Not started | Local audio entries only | T |
| VJ-25.12 | Library | [Asset reuse](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | V6 duplicate project shares audio IDs. Removing a copy preserves the original file. | T |
| VJ-25.13 | Library | [Version history](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | Local audio entries only | T |
| VJ-25.14 | Library | [Metadata management](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | Title and local classification. Duration and size read from WAV. | T |
| VJ-25.15 | Library | [Templates](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | Eleven original editable script starters. Bengali announcement applied through native UI. No project template marketplace. | S |
| VJ-25.16 | Library | [Import](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | V7 imported a long Bengali and English WAV name. Other media formats not requalified. | T |
| VJ-25.17 | Library | [Export](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | V6 selected audio export matched 210342 PCM frames through Windows Save As. | T |
| VJ-25.18 | Library | [Backup](https://elevenlabs.io/docs/overview/administration/assets) | Verified | Windows folder picker created a verified local script backup with original speech and a passage revision. See ScriptBackupTests.cs and SPEECH_EVALUATION.md. | T |
| VJ-25.19 | Library | [Restore](https://elevenlabs.io/docs/overview/administration/assets) | Verified | Windows file picker restored an independent script and three recordings. Selection reopened in a new process. See ScriptBackupTests.cs and SPEECH_EVALUATION.md. | T |
| VJ-25.20 | Library | [Storage management](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | Local audio entries only | T |
| VJ-25.21 | Library | [Duplicate detection](https://elevenlabs.io/docs/overview/administration/assets) | Verified | Native asset scan found 8 exact groups among 21 recordings. Independent PCM comparison agreed. All 21 WAVs remained unchanged. See DuplicateAudio.cs, AudioRecoveryTests.cs and SPEECH_EVALUATION.md. | T |
| VJ-25.22 | Library | [Generation history](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | Local generation history, Bengali search, clock, speed and selection. No shared library. | T |
| VJ-25.23 | Library | [Project recovery](https://elevenlabs.io/docs/overview/administration/assets) | Verified | Restored independent script, audiobook and episode copies. Verified selected edit, chapter order, locked section, turns and masters after restart. See ProductionBackup.cs and SPEECH_EVALUATION.md. | T |
| VJ-25.24 | Library | [Recent projects](https://elevenlabs.io/docs/overview/administration/assets) | Partially supported | V6 Home reopens scripts and standalone audio from the local library. | A |
| VJ-25.25 | Library | [Project archiving](https://elevenlabs.io/docs/overview/administration/assets) | Not started | Local audio entries only | T |
| VJ-26.01 | Developer | [Local REST API](https://elevenlabs.io/docs/api-reference/introduction) | Partially supported | Session token and loopback only | AF |
| VJ-26.02 | Developer | [WebSocket API](https://elevenlabs.io/docs/api-reference/introduction) | Partially supported | Session token and loopback only | AF |
| VJ-26.03 | Developer | [Streaming APIs](https://elevenlabs.io/docs/api-reference/introduction) | Partially supported | Session token and loopback only | AF |
| VJ-26.04 | Developer | [OpenAPI documentation](https://elevenlabs.io/docs/api-reference/introduction) | Verified | Authenticated local HTTP schema 0.2.1 matched docs/openapi.json. Native filter, schema refresh and saved JSON checked. Event streams documented separately. | AF |
| VJ-26.05 | Developer | [Python SDK](https://elevenlabs.io/docs/api-reference/introduction) | Partially supported | Isolated English and Bengali Tiny Swara M jobs with WAV export. Speech only. See test_client.py and Python.md. | AF |
| VJ-26.06 | Developer | [C# SDK](https://elevenlabs.io/docs/api-reference/introduction) | Not started | Session token and loopback only | AF |
| VJ-26.07 | Developer | [CLI tools](https://elevenlabs.io/docs/api-reference/introduction) | Partially supported | UTF-8 script or desktop JSON request to WAV. Verified swara_m output from Integrations. See Python.md. | AF |
| VJ-26.08 | Developer | [API authentication](https://elevenlabs.io/docs/api-reference/introduction) | Verified | test_security and verify_engine.py • HTTP bearer, session scoped | AF |
| VJ-26.09 | Developer | [Local API key management](https://elevenlabs.io/docs/api-reference/introduction) | Not started | Session token and loopback only | AF |
| VJ-26.10 | Developer | [Batch generation](https://elevenlabs.io/docs/api-reference/introduction) | Partially supported | Session token and loopback only | AF |
| VJ-26.11 | Developer | [Job management](https://elevenlabs.io/docs/api-reference/introduction) | Partially supported | Session token and loopback only | AF |
| VJ-26.12 | Developer | [Job cancellation](https://elevenlabs.io/docs/api-reference/introduction) | Verified | test_real • cancelled long speech, no completed file | AF |
| VJ-26.13 | Developer | [Local automation](https://elevenlabs.io/docs/api-reference/introduction) | Partially supported | Session token and loopback only | AF |
| VJ-26.14 | Developer | [Webhooks](https://elevenlabs.io/docs/api-reference/introduction) | Not started | Session token and loopback only | AF |
| VJ-26.15 | Developer | [API examples](https://elevenlabs.io/docs/api-reference/introduction) | Partially supported | Session token and loopback only | AF |
| VJ-26.16 | Developer | [Optional self-hosted server mode](https://elevenlabs.io/docs/api-reference/introduction) | Not started | Session token and loopback only | AF |
| VJ-26.17 | Developer | [Documented extension interfaces](https://elevenlabs.io/docs/api-reference/introduction) | Not started | Session token and loopback only | AF |
| VJ-26.18 | Developer | [Versioned API contracts](https://elevenlabs.io/docs/api-reference/introduction) | Partially supported | Session token and loopback only | AF |
| VJ-27.01 | Workspace | [Workspace management](https://elevenlabs.io/docs/overview/administration/workspaces/overview) | Partially supported | One local library with a custom name and switchable productions. No multi-user roles. | V |
| VJ-27.02 | Workspace | [Shared projects](https://elevenlabs.io/docs/overview/administration/workspaces/overview) | Not started | Single Windows account | V |
| VJ-27.03 | Workspace | [Project comments](https://elevenlabs.io/docs/overview/administration/workspaces/overview) | Not started | Single Windows account | V |
| VJ-27.04 | Workspace | [Version management](https://elevenlabs.io/docs/overview/administration/workspaces/overview) | Not started | Single Windows account | V |
| VJ-27.05 | Workspace | [User permissions](https://elevenlabs.io/docs/overview/administration/workspaces/overview) | Not started | Single Windows account | V |
| VJ-27.06 | Workspace | [Optional self-hosted collaboration](https://elevenlabs.io/docs/overview/administration/workspaces/overview) | Not started | Single Windows account | V |
| VJ-27.07 | Workspace | [Usage analytics](https://elevenlabs.io/docs/overview/administration/workspaces/overview) | Partially supported | Aggregate time and storage from WAV headers. Excludes private references. No telemetry. | V |
| VJ-27.08 | Workspace | [Performance monitoring](https://elevenlabs.io/docs/overview/administration/workspaces/overview) | Partially supported | Current desktop working set and up to 50 recent session jobs. No historic sampling. | V |
| VJ-27.09 | Workspace | [Resource consumption reporting](https://elevenlabs.io/docs/overview/administration/workspaces/overview) | Partially supported | Local audio size by category and aggregate JSON. No billing data or GPU history. | V |
| VJ-27.10 | Workspace | [Audit logs](https://elevenlabs.io/docs/overview/administration/workspaces/overview) | Not started | Single Windows account | V |
| VJ-27.11 | Workspace | [Workspace backup](https://elevenlabs.io/docs/overview/administration/workspaces/overview) | Not started | Single Windows account | V |
| VJ-27.12 | Workspace | [Administrative controls](https://elevenlabs.io/docs/overview/administration/workspaces/overview) | Not started | Single Windows account | V |
| VJ-28.01 | Advertising | [Ad audio from a brief](https://elevenlabs.io/docs/overview/capabilities/ads-engine) | Researching | Need creative planning, rights checks and duration control | R |
| VJ-28.02 | Audio publishing | [Embedded narration player](https://elevenlabs.io/docs/eleven-creative/audio-tools/audio-native) | Researching | Need a secure player and a publishing target | AA |
| VJ-28.03 | Provenance | [Synthetic speech detector](https://elevenlabs.io/docs/eleven-creative/audio-tools/audio-detector) | Researching | Need a calibrated detector and false-positive evaluation | AB |
| VJ-28.04 | Music | [Music marketplace](https://elevenlabs.io/docs/overview/capabilities/music/marketplace) | Researching | No rights exchange or hosted catalog | J |
| VJ-28.05 | Music | [Music fine-tuning](https://elevenlabs.io/docs/api-reference/music/finetunes/get) | Researching | Need cleared music weights and training data | AC |
| VJ-28.06 | Voices | [Voice remixing](https://elevenlabs.io/docs/overview/capabilities/voice-remixing) | Researching | Saved readings use existing voices. No voice identity transformation from instructions. | Y |
| VJ-28.07 | Recognition | [Forced alignment](https://elevenlabs.io/docs/api-reference/forced-alignment/create) | Researching | Need an alignment model and boundary metrics | AE |
| VJ-28.08 | Translation | [Live translation](https://elevenlabs.io/docs/api-reference/realtime-translation/v-1-translation-realtime) | Researching | Need streaming translation and latency tests | N |
| VJ-28.09 | Deployment | [Private infrastructure](https://elevenlabs.io/docs/overview/capabilities/private-deployment) | Researching | No enterprise packaging or policy controls | V |
| VJ-28.10 | Agents | [Telephone receptionist](https://elevenlabs.io/docs/reception-ai/overview) | Researching | Need call transport, model and consent controls | Z |
| VJ-28.11 | Agents | [Appointment scheduling](https://elevenlabs.io/docs/reception-ai/scheduling/overview) | Researching | Need scoped calendar access and conflict checks | Z |
| VJ-28.12 | Agents | [WhatsApp integration](https://elevenlabs.io/docs/eleven-agents/whatsapp) | Researching | Requires external provider and authorization | Z |
| VJ-28.13 | Agents | [Agent regression tests](https://elevenlabs.io/docs/eleven-agents/customization/agent-testing) | Researching | Need conversation runtime and evaluation harness | Z |
| VJ-28.14 | Agents | [Conversation redaction](https://elevenlabs.io/docs/eleven-agents/customization/privacy/conversation-history-redaction) | Researching | Need entity detection and redaction tests | Z |
| VJ-28.15 | Agents | [Agent transfer](https://elevenlabs.io/docs/eleven-agents/customization/tools/system-tools/agent-transfer) | Researching | Need handoff policy and session routing | Z |
| VJ-28.16 | Agents | [Website widget](https://elevenlabs.io/docs/eleven-agents/customization/widget) | Researching | Need web surface and origin controls | Z |
| VJ-28.17 | Integration | [Model Context Protocol](https://elevenlabs.io/docs/eleven-creative/mcp) | Researching | Need tool schemas, permissions and sandboxing | U |
| VJ-28.18 | Administration | [Single sign-on](https://elevenlabs.io/docs/overview/administration/workspaces/sso) | Researching | Need a trusted identity provider | V |
| VJ-28.19 | Administration | [SCIM provisioning](https://elevenlabs.io/docs/overview/administration/workspaces/sso/scim) | Researching | Need directory lifecycle support | V |
| VJ-28.20 | Speech | [Advanced speech model controls](https://elevenlabs.io/docs/overview/capabilities/text-to-speech/eleven-v4) | Researching | Need independent expressive multilingual weights | C |
| VJ-28.21 | Developer | [Multiple socket contexts](https://elevenlabs.io/docs/eleven-api/guides/how-to/websockets/multi-context-web-socket) | Researching | Need context isolation and backpressure | AF |
| VJ-28.22 | Privacy | [Zero retention option](https://elevenlabs.io/docs/eleven-api/resources/zero-retention-mode) | Researching | Need ephemeral processing and verified cleanup | V |
