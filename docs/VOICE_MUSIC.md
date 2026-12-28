# Voice and Music

The Signature desktop scope is fixed. Use [priorities](../TASKS.json) for execution order.
These 307 entries include 293 retained workflows and 14 targeted acceptance checks.
Checks can overlap. Counts describe evidence and do not measure product completion.
Verification applies only to each recorded local case. Listener evaluation is separate.
See the [historical workflow ledger](FEATURE_PARITY_MATRIX.json) for full evidence, model terms and limitations.
Retired workflows and protocol operations are excluded from the active queue.

| Status | Entries |
|---|---:|
| Not Started | 66 |
| In Progress | 0 |
| Partially Implemented | 174 |
| Implemented | 0 |
| Verified | 56 |
| Blocked | 3 |
| Research Required | 8 |

| ID | Area | Workflow or check | Status | Evidence or remaining check |
|---|---|---|---|---|
| VJ-08.01 | Speech | Natural speech generation | Partially Implemented | Two distinct voices. Listener, accent and expressive delivery evaluation remain open. |
| VJ-08.02 | Speech | Expressive speech | Not Started | English and Bengali. No emotional conditioning. MMS noncommercial only. • verify expressive speech |
| VJ-08.03 | Speech | Emotional speech | Not Started | English and Bengali. No emotional conditioning. MMS noncommercial only. • verify emotional speech |
| VJ-08.04 | Speech | Multilingual speech | Verified | Native Bengali and English original narration. Tested both language directions, missing pack recovery, draft, recording selection, restart and exact WAV. See MixedReadingReview.cs, test_speech_join.py, test_narration.py and SPEECH_EVALUATION.md. — None for these two installed original voices. Shared speaker identity remains open. |
| VJ-08.05 | Speech | Bengali speech | Partially Implemented | Resolve unit recognition variants and obtain independent Bengali listener evaluation. |
| VJ-08.06 | Speech | English speech | Verified | Portable English text to waveform • docs/screenshots/speech-dark.jpg and test_real — None for the tested scope |
| VJ-08.07 | Speech | Mixed Bengali-English speech | Verified | Two-pack Tiny Swara and Piper narration, cancellation, retry, history and selected WAV. See SPEECH_EVALUATION.md. — None for the tested scope |
| VJ-08.08 | Speech | Context-aware speech generation | Not Started | English and Bengali. No emotional conditioning. MMS noncommercial only. • verify context-aware speech generation |
| VJ-08.09 | Speech | Long-form narration | Partially Implemented | Twelve short chapters and two cold restarts tested. Full-length books, prolonged operation and real disk exhaustion remain unqualified. |
| VJ-08.10 | Speech | Multi-speaker dialogue | Verified | Local multi-speaker episode with separate original voices, independent pauses, reassembly, restart and restored backup. See DialogueReview.cs, ProductionTests.cs, ScriptBackupTests.cs and docs/WINDOWS_VALIDATION.md. — None for the tested original turns. Listener evaluation and unscripted conversation remain open. |
| VJ-08.11 | Speech | Streaming generation | Not Started | English and Bengali. No emotional conditioning. MMS noncommercial only. • verify streaming generation |
| VJ-08.12 | Speech | Batch generation | Verified | Native original-voice batch with repeated lines, progress, cancellation, restart and changed project rules. Both selected exports matched. See ParagraphReview.cs, verify_speech_audio.py, PendingParagraphTests.cs and docs/WINDOWS_VALIDATION.md. — None for tested original paragraph batches. |
| VJ-08.13 | Speech | Voice selection | Verified | Voice Library and editor selection for mixed and Bengali original voices. Checked a missing pack, incompatible input, project changes, restart and exact selected exports. See VoiceSelectionReview.cs, SignatureTests.cs, verify_speech_audio.py and docs/WINDOWS_VALIDATION.md. — None for the tested voice choices. |
| VJ-08.14 | Speech | Voice preview | Verified | Preview an intact saved original reading or a matching offline Core sample. Preserve the selected export. Five first-use previews and saved reading preference after restart. See CoreVoiceReview.cs, Library.cs, VoiceDesks.cs, AudioRecoveryTests.cs, ProductionTests.cs, ParagraphReview.cs, verify_speech_audio.py and docs/WINDOWS_VALIDATION.md. — None for tested playback. Physical listening checks remain open. |
| VJ-08.15 | Speech | Speaking speed | Verified | Windows rate changes using Piper, Tiny Swara and mixed narration. Verified durations, take settings, project switch, reset and selected WAV. See SpeakingSpeedReview.cs, TakeSpeedTests.cs and SPEECH_EVALUATION.md. — None for the tested voices and rate pair. No perceived pace or quality score. |
| VJ-08.16 | Speech | Pitch control | Verified | Seven relative pitch levels on original Tiny Swara F and M. Real output measured separately from speed. See test_bengali.py, BengaliSpeechReview.cs and SPEECH_EVALUATION.md. — None for the tested scope |
| VJ-08.17 | Speech | Model-supported stability control | Not Started | English and Bengali. No emotional conditioning. MMS noncommercial only. • verify model-supported stability control |
| VJ-08.18 | Speech | Model-supported similarity control | Not Started | English and Bengali. No emotional conditioning. MMS noncommercial only. • verify model-supported similarity control |
| VJ-08.19 | Speech | Style control | Verified | Six editable reading styles. Mixed narration, reset, manual changes, take restoration and exact WAV export. See CoreVoiceReview.cs, VoiceReadingTests.cs and SPEECH_EVALUATION.md. — None for the tested presets. Perceived expressiveness needs listening tests. |
| VJ-08.20 | Speech | Expressiveness control | Not Started | English and Bengali. No emotional conditioning. MMS noncommercial only. • verify expressiveness control |
| VJ-08.21 | Speech | Emotion control | Not Started | English and Bengali. No emotional conditioning. MMS noncommercial only. • verify emotion control |
| VJ-08.22 | Speech | Pronunciation dictionaries | Verified | Shared and project-specific rules, script preview, project switch, cold launch and independent backup round trip. See BengaliSpeechReview.cs, ProjectTests.cs and SPEECH_EVALUATION.md. — None for text replacements on the tested original narrator. |
| VJ-08.23 | Speech | Custom pronunciation | Verified | Local Bengali speech generated and transcribed with different pronunciations of the same script in two projects. See BengaliSpeechReview.cs, ProjectTests.cs and SPEECH_EVALUATION.md. — None for text replacements on the tested original narrator. |
| VJ-08.24 | Speech | Phoneme support | Not Started | English and Bengali. No emotional conditioning. MMS noncommercial only. • verify phoneme support |
| VJ-08.25 | Speech | Text normalization | Partially Implemented | Ambiguous abbreviations, compound identifiers, proper names and other context-dependent expansions remain open. |
| VJ-08.26 | Speech | Number normalization | Partially Implemented | Unlabelled codes, other phone layouts and listener assessment remain open. Nested wrappers are excluded. |
| VJ-08.27 | Speech | Abbreviation handling | Verified | Native dotted name titles and measurement abbreviations kept their source text, correct pause count and exact selected audio after relaunch. See BengaliSpeechReview.cs, test_narration.py, test_bangla_text.py and docs/SPEECH_EVALUATION.md. — Other meanings, unsupported abbreviations and listener evaluation remain outside this check. |
| VJ-08.28 | Speech | Natural pauses | Verified | Independent sentence and paragraph silence in original Bengali, English and mixed readings. Twelve exported WAVs matched the selected takes. See test_bilingual.py, BengaliSpeechReview.cs and SPEECH_EVALUATION.md. — None for the tested scope |
| VJ-08.29 | Speech | Emphasis | Verified | Emphasize a selected speech interval. Four real readings retained exact PCM outside the range and exported after restart. See AudioRecoveryTests.cs, CoreVoiceReview.cs and WINDOWS_VALIDATION.md. — None for the selected audio interval. |
| VJ-08.30 | Speech | Nonverbal expressions where supported | Not Started | English and Bengali. No emotional conditioning. MMS noncommercial only. • verify nonverbal expressions where supported |
| VJ-08.31 | Speech | Selective regeneration | Verified | PassageRetryTests.cs, PassageInsert.cs, AudioRecoveryTests.cs, BengaliSpeechReview.cs and docs/SPEECH_EVALUATION.md — None for the tested original-voice scope. Automatic alignment and listening quality remain open. |
| VJ-08.32 | Speech | Segment regeneration | Verified | Regenerate a selected mixed turn without replacing adjacent takes. Checked cancellation, late work, project switch and reopened WAV. See DialogueReview.cs, ProductionTests.cs, ScriptBackupTests.cs and docs/WINDOWS_VALIDATION.md. — None for the tested original turns. Listener evaluation and unscripted conversation remain open. |
| VJ-08.33 | Speech | Generation history | Verified | CoreVoiceReview.cs, InterfaceReview.cs, ParagraphReview.cs, TakeRemovalTests.cs and docs/WINDOWS_VALIDATION.md — None for local speech history. Storage device failure and simultaneous application instances remain unqualified. |
| VJ-08.34 | Speech | Audio comparison | Verified | TakePairTests.cs, TakeReview.cs, BengaliSpeechReview.cs, MixedReadingReview.cs, docs/SPEECH_EVALUATION.md and docs/WINDOWS_VALIDATION.md — None for the tested local comparison scope. Hardware listening is separate. |
| VJ-08.35 | Speech | Waveform preview | Verified | Waveform of actual generated speech • docs/screenshots/speech-dark.jpg — None for the tested scope |
| VJ-08.36 | Speech | Audio quality analysis | Verified | Audio/Player.cs, Audio/Media.cs, ParagraphReview.cs, DialogueReview.cs, AudioRecoveryTests.cs and docs/SPEECH_EVALUATION.md — None for these local signal checks. Perceptual listening and true-peak metering are outside the verified scope. |
| VJ-08.37 | Speech | WAV export | Verified | Media.cs, AudioRecoveryTests.cs, BengaliSpeechReview.cs, scripts/verify_speech_audio.py and docs/SPEECH_EVALUATION.md — None for tested local exports. Other input formats and physical listening are outside this scope. |
| VJ-08.38 | Speech | MP3 export | Verified | Media.cs, AudioRecoveryTests.cs, BengaliSpeechReview.cs, scripts/verify_speech_audio.py and docs/SPEECH_EVALUATION.md — None for tested local exports. Other input formats and physical listening are outside this scope. |
| VJ-08.39 | Speech | FLAC export | Verified | Media.cs, AudioRecoveryTests.cs, BengaliSpeechReview.cs, scripts/verify_speech_audio.py and docs/SPEECH_EVALUATION.md — None for tested local exports. Other input formats and physical listening are outside this scope. |
| VJ-08.40 | Speech | OGG export | Verified | Media.cs, AudioRecoveryTests.cs, BengaliSpeechReview.cs, scripts/verify_speech_audio.py and docs/SPEECH_EVALUATION.md — None for tested local exports. Other input formats and physical listening are outside this scope. |
| VJ-08.41 | Speech | Additional appropriate formats | Verified | Lossless AIFF PCM and ALAC M4A. Native Windows picker and decoded WAV comparisons for both formats. See AudioRecoveryTests.cs and SPEECH_EVALUATION.md. — None for tested exports |
| VJ-09.01 | Voices | Instant Voice Cloning | Partially Implemented | OpenVoice V2 converted Tiny Swara, Piper and mixed speech with two synthetic references. Human speaker match and pronunciation review remain open. • verify instant voice cloning |
| VJ-09.02 | Voices | Professional Voice Cloning | Not Started | Reference timbre only, similarity needs listening tests • verify professional voice cloning |
| VJ-09.03 | Voices | Genuine voice model training | Partially Implemented | Multi-take decoder adaptation and held-out audio diagnostics. No human voice similarity score. See Training.md. • verify genuine voice model training |
| VJ-09.04 | Voices | Model fine-tuning | Partially Implemented | Reference timbre only, similarity needs listening tests • verify model fine-tuning |
| VJ-09.05 | Voices | Text-to-voice design | Not Started | A licensed local text-to-voice identity model and evaluation are still required. |
| VJ-09.06 | Voices | Voice profile creation | Partially Implemented | Protected reference profile and preview reloaded after a cold restart. No training or identity validation. • verify voice profile creation |
| VJ-09.07 | Voices | Voice mixing where supported | Not Started | Reference timbre only, similarity needs listening tests • verify voice mixing where supported |
| VJ-09.08 | Voices | Voice comparison | Partially Implemented | Original and generated audio both advanced on the muted native device. No blind comparison or speaker-similarity rating. • verify voice comparison |
| VJ-09.09 | Voices | Voice preview | Partially Implemented | A saved protected preview reopened on Windows. Withdrawal denied reuse. No perceptual assessment. • verify voice preview |
| VJ-09.10 | Voices | Voice quality evaluation | Partially Implemented | Measured near-full counts, duration and four Bengali machine readbacks. Listener review remains necessary. • verify voice quality evaluation |
| VJ-09.11 | Voices | Voice similarity evaluation | Not Started | Reference timbre only, similarity needs listening tests • verify voice similarity evaluation |
| VJ-09.12 | Voices | Voice library | Partially Implemented | Voice Library supports categories, availability, language, script and recent use. Linked profiles stay in My voices. No shared catalog. • verify voice library |
| VJ-09.13 | Voices | Voice categories | Verified | Assign and filter multiple categories per original voice. Save, cancel and reopen the library. See CoreVoiceReview.cs, VoiceReadingTests.cs and WINDOWS_VALIDATION.md. — None for local original voice categories. |
| VJ-09.14 | Voices | Voice search | Verified | Protected voice search in two native workspaces with English and Bengali terms, combined filters and reset. See DatasetTests.cs and BengaliSpeechReview.cs. — None for the tested scope |
| VJ-09.15 | Voices | Voice favorites | Verified | Protected favorites persist after reopening. Both private lists filter favorites and retain access restrictions. See DatasetTests.cs and BengaliSpeechReview.cs. — None for the tested scope |
| VJ-09.16 | Voices | Voice tagging | Verified | Protected tag editing, tag dropdown, exact multiword tags, case matching and reset. See DatasetTests.cs and BengaliSpeechReview.cs. — None for the tested scope |
| VJ-09.17 | Voices | Voice import | Partially Implemented | Reference timbre only, similarity needs listening tests • verify voice import |
| VJ-09.18 | Voices | Voice export | Partially Implemented | Reference timbre only, similarity needs listening tests • verify voice export |
| VJ-09.19 | Voices | Voice backup | Not Started | Reference timbre only, similarity needs listening tests • verify voice backup |
| VJ-09.20 | Voices | Consent-based voice sharing | Not Started | Reference timbre only, similarity needs listening tests • verify consent-based voice sharing |
| VJ-09.21 | Voices | Voice profile editing | Verified | WinUI edits name, description, tags and variety with version checks. Protected preview and source permission preserved. See DatasetTests.cs and BengaliSpeechReview.cs. — None for the tested scope |
| VJ-09.22 | Voices | Voice metadata management | Partially Implemented | Editable protected tags and variety labels, model and revision kept fixed. No external profile interchange. • verify voice metadata management |
| VJ-10.01 | Training | Guided microphone recording | Partially Implemented | Private staging uses the existing capture device. Live microphone and interruption during capture remain untested. • verify guided microphone recording |
| VJ-10.02 | Training | Audio file import | Partially Implemented | Two private WAV copies imported together. Windows picker added another fixture on restart. Other formats and physical drop remain unqualified. • verify audio file import |
| VJ-10.03 | Training | Recording scripts | Partially Implemented | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify recording scripts |
| VJ-10.04 | Training | Bengali recording scripts | Partially Implemented | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify bengali recording scripts |
| VJ-10.05 | Training | English recording scripts | Partially Implemented | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify english recording scripts |
| VJ-10.06 | Training | Multilingual recording scripts | Partially Implemented | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify multilingual recording scripts |
| VJ-10.07 | Training | Dataset creation | Partially Implemented | V8 five-step local save, Bengali draft restart and independent purposes. Permission is local attestation only. No training integration. • verify dataset creation |
| VJ-10.08 | Training | Dataset organization | Partially Implemented | Local filtering, revisions and regional coverage by district, variety and current adaptation grant. Large collections and multi-device restore remain open. • verify dataset organization |
| VJ-10.09 | Training | Automatic transcription | Partially Implemented | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify automatic transcription |
| VJ-10.10 | Training | Audio segmentation | Partially Implemented | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify audio segmentation |
| VJ-10.11 | Training | Silence detection | Partially Implemented | Quiet proportion from 50 ms PCM windows. No speech detector or noise estimate. • verify silence detection |
| VJ-10.12 | Training | Noise detection | Not Started | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify noise detection |
| VJ-10.13 | Training | Clipping detection | Partially Implemented | Input and rendered-window checks plus near-full sample counts on private PCM. No intersample peak detection. • verify clipping detection |
| VJ-10.14 | Training | Audio quality scoring | Not Started | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify audio quality scoring |
| VJ-10.15 | Training | Duplicate detection | Partially Implemented | Batch rollback on matching normalized PCM in a dataset. No perceptual or cross-dataset speaker matching. • verify duplicate detection |
| VJ-10.16 | Training | Dataset cleaning | Partially Implemented | Private remove, replace and exact sample recovery with revision retention. No automatic noise removal. • verify dataset cleaning |
| VJ-10.17 | Training | Dataset validation | Partially Implemented | Regional counts exclude missing, expired, withdrawn and ineligible datasets. Distinct audio and transcript counts are metadata checks only. • verify dataset validation |
| VJ-10.18 | Training | Training configuration | Partially Implemented | Native training configuration selects personal references and requires a separate purpose confirmation. No transfer of dataset grants. • verify training configuration |
| VJ-10.19 | Training | Automatic training recommendations | Not Started | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify automatic training recommendations |
| VJ-10.20 | Training | Beginner training mode | Partially Implemented | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify beginner training mode |
| VJ-10.21 | Training | Advanced training mode | Partially Implemented | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify advanced training mode |
| VJ-10.22 | Training | GPU detection | Verified | Hardware.Detect, ONNX profile and CUDA training on GTX 1650. See Acceleration.md — None for the tested scope |
| VJ-10.23 | Training | VRAM monitoring | Partially Implemented | NVIDIA free VRAM snapshot on refresh and CUDA allocation checks. No continuous chart. • verify vram monitoring |
| VJ-10.24 | Training | RAM monitoring | Not Started | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify ram monitoring |
| VJ-10.25 | Training | Real training progress | Partially Implemented | Local worker reports epoch progress. Final state observed in an isolated desktop run. • verify real training progress |
| VJ-10.26 | Training | Training loss visualization | Partially Implemented | Current checkpoint held-out validation metrics and recent loss bars. No speaker similarity rating. • verify training loss visualization |
| VJ-10.27 | Training | Estimated remaining time | Partially Implemented | Long-run calibration, live device switching and physical GPU qualification remain open. |
| VJ-10.28 | Training | Training logs | Partially Implemented | Raw training events and a full history across sessions remain out of scope. |
| VJ-10.29 | Training | Training checkpoints | Partially Implemented | One previous checkpoint. Double failure requires private recovery. No real speaker evaluation. |
| VJ-10.30 | Training | Pause and resume where supported | Partially Implemented | Resume at completed epochs, same PCM check for new single-reference checkpoints and ordered dataset check for multi-take training. No mid-epoch state. • verify pause and resume where supported |
| VJ-10.31 | Training | Training cancellation | Partially Implemented | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify training cancellation |
| VJ-10.32 | Training | Failed training recovery | Partially Implemented | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify failed training recovery |
| VJ-10.33 | Training | Model evaluation | Partially Implemented | Per-epoch held-out loss, peak and quiet windows verified on synthetic CPU and CUDA runs. Listener evaluation outstanding. • verify model evaluation |
| VJ-10.34 | Training | Reference comparison | Partially Implemented | Bengali reference and trained outputs on one script from the same conditioning profile. No listening scores. • verify reference comparison |
| VJ-10.35 | Training | Test sentence generation | Partially Implemented | Generated both comparison clips without changing the trained playback preference. No real speaker evaluation. • verify test sentence generation |
| VJ-10.36 | Training | Trained model version management | Partially Implemented | One previous checkpoint. Double failure requires private recovery. No real speaker evaluation. |
| VJ-10.37 | Training | Trained model export | Partially Implemented | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify trained model export |
| VJ-10.38 | Training | Local model backup | Partially Implemented | 22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md • verify local model backup |
| VJ-11.01 | Audio processing | Speech-to-speech conversion | Partially Implemented | Converted a synthetic Bengali recording with an authorized synthetic reference. No identity score. • verify speech-to-speech conversion |
| VJ-11.02 | Audio processing | Voice Changer | Partially Implemented | Separate Voice changer with explicit confirmation. Actual ONNX conversion through the desktop service. No live streaming. • verify voice changer |
| VJ-11.03 | Audio processing | Voice Isolator | Not Started | Mono offline output • verify voice isolator |
| VJ-11.04 | Audio processing | Voice conversion | Partially Implemented | Mono offline output • verify voice conversion |
| VJ-11.05 | Audio processing | Background noise removal | Partially Implemented | Nonstationary noise and real recordings need independent listening evaluation. |
| VJ-11.06 | Audio processing | Vocal separation | Not Started | Mono offline output • verify vocal separation |
| VJ-11.07 | Audio processing | Instrumental separation | Not Started | Mono offline output • verify instrumental separation |
| VJ-11.08 | Audio processing | Background audio separation | Not Started | Mono offline output • verify background audio separation |
| VJ-11.09 | Audio processing | Audio enhancement | Partially Implemented | Mono offline output • verify audio enhancement |
| VJ-11.10 | Audio processing | Voice restoration | Not Started | Mono offline output • verify voice restoration |
| VJ-11.11 | Audio processing | Audio repair where supported | Not Started | Mono offline output • verify audio repair where supported |
| VJ-11.12 | Audio processing | Loudness normalization | Partially Implemented | Mono offline output • verify loudness normalization |
| VJ-11.13 | Audio processing | Equalization | Partially Implemented | Mono offline output • verify equalization |
| VJ-11.14 | Audio processing | Compression | Partially Implemented | Mono offline output • verify compression |
| VJ-11.15 | Audio processing | Limiting | Partially Implemented | Mono offline output • verify limiting |
| VJ-11.16 | Audio processing | Reverb | Not Started | Mono offline output • verify reverb |
| VJ-11.17 | Audio processing | Audio effects | Partially Implemented | Mono offline output • verify audio effects |
| VJ-11.18 | Audio processing | Pitch shifting | Partially Implemented | Mono offline output • verify pitch shifting |
| VJ-11.19 | Audio processing | Time stretching | Partially Implemented | Mono offline output • verify time stretching |
| VJ-11.20 | Audio processing | Silence removal | Partially Implemented | Mono offline output • verify silence removal |
| VJ-11.21 | Audio processing | Audio trimming | Partially Implemented | Mono offline output • verify audio trimming |
| VJ-11.22 | Audio processing | Audio splitting | Not Started | Mono offline output • verify audio splitting |
| VJ-11.23 | Audio processing | Audio merging | Partially Implemented | Mono offline output • verify audio merging |
| VJ-11.24 | Audio processing | Fade in | Partially Implemented | Mono offline output • verify fade in |
| VJ-11.25 | Audio processing | Fade out | Partially Implemented | Mono offline output • verify fade out |
| VJ-11.26 | Audio processing | Audio format conversion | Partially Implemented | Mono offline output • verify audio format conversion |
| VJ-11.27 | Audio processing | Sample rate conversion | Partially Implemented | Mono offline output • verify sample rate conversion |
| VJ-11.28 | Audio processing | Channel conversion | Partially Implemented | Mono offline output • verify channel conversion |
| VJ-11.29 | Audio processing | Real-time voice conversion where supported | Not Started | Mono offline output • verify real-time voice conversion where supported |
| VJ-12.01 | Recognition | Multilingual transcription | Partially Implemented | Segment accuracy varies, no speaker model • verify multilingual transcription |
| VJ-12.02 | Recognition | Bengali transcription | Partially Implemented | Noisy speech, long uninterrupted speech and real speakers need independent assessment. |
| VJ-12.03 | Recognition | English transcription | Verified | Tools on English test clip • docs/screenshots/transcript.jpg and test_real — None for the tested scope |
| VJ-12.04 | Recognition | Mixed-language transcription | Partially Implemented | Four word edits in one nine-word mixed clip. See SPEECH_EVALUATION.md • verify mixed-language transcription |
| VJ-12.05 | Recognition | Automatic language detection | Partially Implemented | Segment accuracy varies, no speaker model • verify automatic language detection |
| VJ-12.06 | Recognition | Real-time transcription | Not Started | Segment accuracy varies, no speaker model • verify real-time transcription |
| VJ-12.07 | Recognition | Word-level timestamps | Verified | Observed Bengali word starts with native navigation, splitting and local JSON export. See recognition.py, CaptionTests.cs and SPEECH_EVALUATION.md. — None for the tested scope. Human alignment quality remains ungraded. |
| VJ-12.08 | Recognition | Sentence-level timestamps | Partially Implemented | Noisy speech, long uninterrupted speech and real speakers need independent assessment. |
| VJ-12.09 | Recognition | Speaker diarization | Not Started | Segment accuracy varies, no speaker model • verify speaker diarization |
| VJ-12.10 | Recognition | Speaker labeling | Partially Implemented | Manual per-cue speaker labels and local assignment. Automatic diarization remains open. • verify speaker labeling |
| VJ-12.11 | Recognition | Audio event detection where supported | Not Started | Segment accuracy varies, no speaker model • verify audio event detection where supported |
| VJ-12.12 | Recognition | Transcript editing | Partially Implemented | Timed editor, bilingual multiline autosave, split, merge and undo. Keyboard focus tested. Narrator pending. • verify transcript editing |
| VJ-12.13 | Recognition | Transcript search | Partially Implemented | Local recording title and transcript presence filters. Cue and speaker search within one track. No cross-recording full text index. • verify transcript search |
| VJ-12.14 | Recognition | Subtitle generation | Partially Implemented | Segment accuracy varies, no speaker model • verify subtitle generation |
| VJ-12.15 | Recognition | Subtitle alignment | Partially Implemented | Noisy speech, long uninterrupted speech and real speakers need independent assessment. |
| VJ-12.16 | Recognition | Transcript correction | Partially Implemented | Local replacement and multiline corrections. No language model correction. • verify transcript correction |
| VJ-12.17 | Recognition | Batch transcription | Partially Implemented | Two synthetic Bengali clips processed in sequence. Existing saved tracks are skipped. No asynchronous queue resume. • verify batch transcription |
| VJ-12.18 | Recognition | SRT export | Verified | Local UTF-8 SubRip export from edited cues. Multiline Bengali, timing, cancellation, locked destination and Windows round trip. CaptionTests.cs. — None for the tested scope |
| VJ-12.19 | Recognition | VTT export | Verified | Plain WebVTT export with escaped text, millisecond timing and native round trip. CaptionTests.cs. Styling excluded. — None for the tested scope |
| VJ-12.20 | Recognition | TXT export | Verified | UTF-8 plain text in cue order, multiline Bengali and English, exact output assertion in CaptionTests.cs. No timing in text. — None for the tested scope |
| VJ-12.21 | Recognition | JSON export | Verified | Timed JSON with speaker labels, local IDs excluded. CaptionTests.cs and native round trip. No external schema compatibility. — None for the tested scope |
| VJ-12.22 | Recognition | Additional supported formats | Not Started | Segment accuracy varies, no speaker model • verify additional supported formats |
| VJ-12.23 | Recognition | Recognition keyterm prompting | Partially Implemented | Limited Bengali samples. English and translated tracks do not accept hints. |
| VJ-13.01 | Dubbing | Automatic audio dubbing | Partially Implemented | English translation, audio export, drift possible • verify automatic audio dubbing |
| VJ-13.03 | Dubbing | Professional dubbing studio | Not Started | English translation, audio export, drift possible • verify professional dubbing studio |
| VJ-13.04 | Dubbing | Speaker detection | Not Started | English translation, audio export, drift possible • verify speaker detection |
| VJ-13.05 | Dubbing | Speaker identification | Not Started | English translation, audio export, drift possible • verify speaker identification |
| VJ-13.06 | Dubbing | Speaker-specific voice assignment | Verified | Manual exact speaker labels with confirmed references. Native group apply, undo, redo, source reset and a timed three-line synthetic dub. See SpeechDubReview.cs and SPEECH_EVALUATION.md. — None for the tested scope |
| VJ-13.07 | Dubbing | Multilingual translation | Partially Implemented | English translation, audio export, drift possible • verify multilingual translation |
| VJ-13.08 | Dubbing | Bengali translation | Not Started | English translation, audio export, drift possible • verify bengali translation |
| VJ-13.09 | Dubbing | English translation | Partially Implemented | Whisper Tiny returned unrelated English for one synthetic Bengali sentence. Preserve and check the original. • verify english translation |
| VJ-13.10 | Dubbing | Voice identity preservation | Partially Implemented | English translation, audio export, drift possible • verify voice identity preservation |
| VJ-13.11 | Dubbing | Timing preservation | Partially Implemented | Manual timings and distinct local voices. Human sync and listening checks remain open. |
| VJ-13.12 | Dubbing | Emotion preservation where supported | Not Started | English translation, audio export, drift possible • verify emotion preservation where supported |
| VJ-13.13 | Dubbing | Background audio preservation | Not Started | English translation, audio export, drift possible • verify background audio preservation |
| VJ-13.14 | Dubbing | Original audio comparison | Verified | CuePlaybackTests.cs, DubLine.cs, SpeechDubReview.cs and docs/SPEECH_EVALUATION.md — None for alternating cue playback. Perceptual speech and video sync remain unmeasured. |
| VJ-13.15 | Dubbing | Transcript editing | Partially Implemented | English translation, audio export, drift possible • verify transcript editing |
| VJ-13.16 | Dubbing | Translation editing | Partially Implemented | English translation, audio export, drift possible • verify translation editing |
| VJ-13.17 | Dubbing | Segment regeneration | Verified | DubLine.cs, VoiceProduction.cs, SpeechDubReview.cs, scripts/verify_speech_audio.py and docs/SPEECH_EVALUATION.md — None for original-model line replacement. Reference lines always regenerate. |
| VJ-13.18 | Dubbing | Timeline synchronization | Partially Implemented | English translation, audio export, drift possible • verify timeline synchronization |
| VJ-13.19 | Dubbing | Subtitle generation | Partially Implemented | English translation, audio export, drift possible • verify subtitle generation |
| VJ-13.20 | Dubbing | Subtitle editing | Partially Implemented | English translation, audio export, drift possible • verify subtitle editing |
| VJ-13.21 | Dubbing | Multiple language versions | Partially Implemented | Original and English subtitle streams survived extraction from both local video containers. No additional translated audio versions. • verify multiple language versions |
| VJ-13.22 | Dubbing | Audio export | Partially Implemented | Manual timings and distinct local voices. Human sync and listening checks remain open. |
| VJ-13.25 | Dubbing | Singing voice localization where technically and legally supported | Not Started | English translation, audio export, drift possible • verify singing voice localization where technically and legally supported |
| VJ-14.01 | Music | Text-to-music | Not Started | Need cleared music weights and memory benchmark • verify text-to-music |
| VJ-14.02 | Music | Instrumental generation | Not Started | Need cleared music weights and memory benchmark • verify instrumental generation |
| VJ-14.03 | Music | Vocal music generation | Not Started | Need cleared music weights and memory benchmark • verify vocal music generation |
| VJ-14.04 | Music | Lyrics-based generation | Not Started | Need cleared music weights and memory benchmark • verify lyrics-based generation |
| VJ-14.05 | Music | Music continuation | Not Started | Need cleared music weights and memory benchmark • verify music continuation |
| VJ-14.06 | Music | Music variations | Not Started | Need cleared music weights and memory benchmark • verify music variations |
| VJ-14.07 | Music | Music editing | Not Started | Need cleared music weights and memory benchmark • verify music editing |
| VJ-14.08 | Music | Genre control | Not Started | Need cleared music weights and memory benchmark • verify genre control |
| VJ-14.09 | Music | Mood control | Not Started | Need cleared music weights and memory benchmark • verify mood control |
| VJ-14.10 | Music | Tempo control where supported | Not Started | Need cleared music weights and memory benchmark • verify tempo control where supported |
| VJ-14.11 | Music | Duration control | Not Started | Need cleared music weights and memory benchmark • verify duration control |
| VJ-14.12 | Music | Instrument selection where supported | Not Started | Need cleared music weights and memory benchmark • verify instrument selection where supported |
| VJ-14.13 | Music | Music preview | Partially Implemented | Check additional formats and missing files. Generation needs a separately licensed model. |
| VJ-14.14 | Music | Music asset library | Partially Implemented | Check additional formats and missing files. Generation needs a separately licensed model. |
| VJ-14.15 | Music | Music export | Partially Implemented | Check additional formats and missing files. Generation needs a separately licensed model. |
| VJ-14.16 | Music | Batch generation | Not Started | Need cleared music weights and memory benchmark • verify batch generation |
| VJ-19.01 | Studio | Multi-track timeline | Partially Implemented | Named local mixes survive reopening independently. No video tracks. • verify multi-track timeline |
| VJ-19.02 | Studio | Audio tracks | Verified | Added local track and rendered a mix • docs/screenshots/timeline-light.jpg and MixWithOffset — None for the tested scope |
| VJ-19.05 | Studio | Music tracks | Partially Implemented | Select music-tagged assets and mix at an offset with independent gain. Checked with a pitched chime. No tempo grid or stems. • verify music tracks |
| VJ-19.07 | Studio | Caption tracks | Partially Implemented | Optional original and English tracks follow sample-aligned trim, split and offset. Voice IDs excluded. Two selectable text streams checked in both video formats. No visual subtitle lane. • verify caption tracks |
| VJ-19.09 | Studio | Waveform visualization | Partially Implemented | Independent local mixes, mono audio only • verify waveform visualization |
| VJ-19.10 | Studio | Timeline zoom | Partially Implemented | Independent local mixes, mono audio only • verify timeline zoom |
| VJ-19.11 | Studio | Timeline navigation | Partially Implemented | Independent local mixes, mono audio only • verify timeline navigation |
| VJ-19.12 | Studio | Drag-and-drop media | Partially Implemented | Independent local mixes, mono audio only • verify drag-and-drop media |
| VJ-19.13 | Studio | Clip selection | Partially Implemented | Independent local mixes, mono audio only • verify clip selection |
| VJ-19.14 | Studio | Clip editing | Partially Implemented | Independent local mixes, mono audio only • verify clip editing |
| VJ-19.15 | Studio | Trim | Partially Implemented | Non-destructive offsets and trim lengths checked against PCM in ProductionTests.cs. • verify trim |
| VJ-19.16 | Studio | Split | Verified | Unlocked mono clip split at the nearest 22,050 Hz sample outside fades. Source, timing, gain and rendered PCM retained through undo, redo and reopen. ProductionTests.cs and Windows timeline run. — None for the tested scope |
| VJ-19.17 | Studio | Merge | Partially Implemented | Join adjoining sections of the same take with matching settings. Verified identical PCM. Other sources require mix rendering. • verify merge |
| VJ-19.18 | Studio | Crop | Verified | Sample-accurate crop from a recognized word range or an Audio Studio selection into a new recording. See AudioCrop.cs, AudioRecoveryTests.cs and SPEECH_EVALUATION.md. — None for this local scope |
| VJ-19.19 | Studio | Track volume | Partially Implemented | Independent local mixes, mono audio only • verify track volume |
| VJ-19.20 | Studio | Mute | Partially Implemented | Independent local mixes, mono audio only • verify mute |
| VJ-19.21 | Studio | Solo | Partially Implemented | Independent local mixes, mono audio only • verify solo |
| VJ-19.22 | Studio | Track locking | Partially Implemented | Lock protects timeline controls. No multi-user editing. • verify track locking |
| VJ-19.23 | Studio | Fade in | Verified | Independent linear fade-in on mono audio. All samples checked for four envelope cases including split and native range edits in ProductionTests.cs and WINDOWS_VALIDATION.md. — None for the tested scope |
| VJ-19.24 | Studio | Fade out | Verified | Independent linear fade-out on mono audio. Sample comparison through the final frame, split, join and separate Windows controls. ProductionTests.cs and WINDOWS_VALIDATION.md. — None for the tested scope |
| VJ-19.25 | Studio | Audio effects | Partially Implemented | Independent local mixes, mono audio only • verify audio effects |
| VJ-19.27 | Studio | Volume automation | Partially Implemented | Source-anchored linear adjustment across the saved clip. Exact PCM through split, undo, join and reopen. No multi-point editor. • verify volume automation |
| VJ-19.28 | Studio | Script editor | Partially Implemented | Independent local mixes, mono audio only • verify script editor |
| VJ-19.29 | Studio | Voice assignment | Partially Implemented | Independent local mixes, mono audio only • verify voice assignment |
| VJ-19.30 | Studio | Pronunciation management | Partially Implemented | Independent local mixes, mono audio only • verify pronunciation management |
| VJ-19.32 | Studio | Media preview | Partially Implemented | Independent local mixes, mono audio only • verify media preview |
| VJ-19.33 | Studio | Media library | Partially Implemented | Independent local mixes, mono audio only • verify media library |
| VJ-19.34 | Studio | Project templates | Not Started | Independent local mixes, mono audio only • verify project templates |
| VJ-19.35 | Studio | Non-destructive editing | Partially Implemented | Independent local mixes, mono audio only • verify non-destructive editing |
| VJ-19.36 | Studio | Undo | Partially Implemented | Invoked Undo for split and join in the native Timeline. History stays within the active project. • verify undo |
| VJ-19.37 | Studio | Redo | Partially Implemented | Invoked Redo for split and join. History is session-only. • verify redo |
| VJ-19.38 | Studio | Autosave | Partially Implemented | Independent local mixes, mono audio only • verify autosave |
| VJ-19.39 | Studio | Crash recovery | Partially Implemented | One previous named mix stored with the current edit. Reopen and recover as a separate copy. No physical crash or full library recovery test. • verify crash recovery |
| VJ-19.40 | Studio | Selective regeneration | Partially Implemented | Independent local mixes, mono audio only • verify selective regeneration |
| VJ-19.41 | Studio | Background rendering | Partially Implemented | Independent local mixes, mono audio only • verify background rendering |
| VJ-19.42 | Studio | Project rendering | Partially Implemented | Independent local mixes, mono audio only • verify project rendering |
| VJ-19.43 | Studio | Audio export | Partially Implemented | Independent local mixes, mono audio only • verify audio export |
| VJ-20.01 | Books and podcasts | Document import | Partially Implemented | Named books and scripted episodes. No automated scriptwriting. • verify document import |
| VJ-20.02 | Books and podcasts | TXT import | Partially Implemented | Named books and scripted episodes. No automated scriptwriting. • verify txt import |
| VJ-20.03 | Books and podcasts | PDF import where supported | Not Started | Named books and scripted episodes. No automated scriptwriting. • verify pdf import where supported |
| VJ-20.04 | Books and podcasts | DOCX import | Partially Implemented | Named books and scripted episodes. No automated scriptwriting. • verify docx import |
| VJ-20.05 | Books and podcasts | EPUB import where supported | Partially Implemented | Named books and scripted episodes. No automated scriptwriting. • verify epub import where supported |
| VJ-20.06 | Books and podcasts | Chapter management | Partially Implemented | Long books and perceptual quality need independent evaluation. |
| VJ-20.07 | Books and podcasts | Long-form narration | Partially Implemented | Long books and perceptual quality need independent evaluation. |
| VJ-20.08 | Books and podcasts | Multiple character voices | Partially Implemented | Named books and scripted episodes. No automated scriptwriting. • verify multiple character voices |
| VJ-20.09 | Books and podcasts | Narrator selection | Partially Implemented | Named books and scripted episodes. No automated scriptwriting. • verify narrator selection |
| VJ-20.10 | Books and podcasts | Paragraph-level voice assignment | Partially Implemented | One narrator per script turn or chapter. No inline direction tags. • verify paragraph-level voice assignment |
| VJ-20.11 | Books and podcasts | Paragraph locking | Partially Implemented | Long books and perceptual quality need independent evaluation. |
| VJ-20.12 | Books and podcasts | Pronunciation management | Partially Implemented | Named books and scripted episodes. No automated scriptwriting. • verify pronunciation management |
| VJ-20.13 | Books and podcasts | Selective regeneration | Partially Implemented | Long books and perceptual quality need independent evaluation. |
| VJ-20.14 | Books and podcasts | Automatic quality checks | Partially Implemented | Independent listening and speech alignment pending. |
| VJ-20.15 | Books and podcasts | Failed segment recovery | Partially Implemented | Long books and perceptual quality need independent evaluation. |
| VJ-20.16 | Books and podcasts | Actor-guided speech delivery | Not Started | Named books and scripted episodes. No automated scriptwriting. • verify actor-guided speech delivery |
| VJ-20.17 | Books and podcasts | AI podcast script generation | Not Started | Named books and scripted episodes. No automated scriptwriting. • verify ai podcast script generation |
| VJ-20.18 | Books and podcasts | Multi-speaker podcasts | Partially Implemented | Long books and perceptual quality need independent evaluation. |
| VJ-20.19 | Books and podcasts | Document-to-podcast | Partially Implemented | Import lines with speaker names from a script. No AI summary or dialogue generation. • verify document-to-podcast |
| VJ-20.20 | Books and podcasts | Chapter export | Verified | Numbered WAV files after chapter reordering. Windows folder picker and independent PCM checks. See SectionFile.cs and SPEECH_EVALUATION.md. — None for the tested scope |
| VJ-20.21 | Books and podcasts | Complete audiobook export | Verified | Reordered book reopened after restart and book switch. Windows FLAC export matched all 279,741 samples. See SPEECH_EVALUATION.md and DialogueReview.cs. — None for the tested scope |
| VJ-20.22 | Books and podcasts | Complete podcast export | Verified | Three-turn episode reopened after restart. Windows WAV export matched all 184,689 samples. See SPEECH_EVALUATION.md and DialogueReview.cs. — None for the tested scope |
| VJ-21.01 | Performance | Microphone performance recording | Partially Implemented | No explicit performance controller • verify microphone performance recording |
| VJ-21.02 | Performance | Reference performance import | Partially Implemented | No explicit performance controller • verify reference performance import |
| VJ-21.03 | Performance | Speech delivery guidance | Not Started | No explicit performance controller • verify speech delivery guidance |
| VJ-21.04 | Performance | Timing preservation | Partially Implemented | No explicit performance controller • verify timing preservation |
| VJ-21.05 | Performance | Emphasis preservation | Not Started | No explicit performance controller • verify emphasis preservation |
| VJ-21.06 | Performance | Emotion preservation where supported | Not Started | No explicit performance controller • verify emotion preservation where supported |
| VJ-21.07 | Performance | Speaking style preservation where supported | Not Started | No explicit performance controller • verify speaking style preservation where supported |
| VJ-21.08 | Performance | Original and generated performance comparison | Not Started | No explicit performance controller • verify original and generated performance comparison |
| VJ-21.09 | Performance | Individual segment regeneration | Not Started | No explicit performance controller • verify individual segment regeneration |
| VJ-25.01 | Library | Central asset library | Partially Implemented | V6 local audio list and grid. Private references are separate. No image or video library. • verify central asset library |
| VJ-25.02 | Library | Project management | Partially Implemented | V7 mixed Bengali script and selected audio reopened after restart. Duplicate links protected shared media. See WINDOWS_VALIDATION.md. • verify project management |
| VJ-25.03 | Library | Project folders | Not Started | Local audio entries only • verify project folders |
| VJ-25.04 | Library | Media search | Partially Implemented | Local title and script search. Bengali name lookup verified in V6. • verify media search |
| VJ-25.05 | Library | Filtering | Partially Implemented | Local type filters and sort. Imported audio filter exercised in V6. • verify filtering |
| VJ-25.06 | Library | Tags | Partially Implemented | Nested folders and multi-tag organization remain open. |
| VJ-25.07 | Library | Categories | Partially Implemented | Local audio categories. Music and effects are user classifications only. • verify categories |
| VJ-25.08 | Library | Favorites | Partially Implemented | Local project, tool and template stars. No synchronization. • verify favorites |
| VJ-25.09 | Library | Audio previews | Partially Implemented | V6 shared player, measured waveform and muted seek position. No listening score. • verify audio previews |
| VJ-25.12 | Library | Asset reuse | Partially Implemented | V6 duplicate project shares audio IDs. Removing a copy preserves the original file. • verify asset reuse |
| VJ-25.13 | Library | Version history | Partially Implemented | Local audio entries only • verify version history |
| VJ-25.14 | Library | Metadata management | Partially Implemented | Title and local classification. Duration and size read from WAV. • verify metadata management |
| VJ-25.15 | Library | Templates | Partially Implemented | Eleven original editable script starters. Bengali announcement applied through native UI. No project template marketplace. • verify templates |
| VJ-25.16 | Library | Import | Partially Implemented | V7 imported a long Bengali and English WAV name. Other media formats not requalified. • verify import |
| VJ-25.17 | Library | Export | Partially Implemented | V6 selected audio export matched 210342 PCM frames through Windows Save As. • verify export |
| VJ-25.18 | Library | Backup | Verified | Windows folder picker created a verified local script backup with original speech and a passage revision. See ScriptBackupTests.cs and SPEECH_EVALUATION.md. — No full library snapshot or cloud synchronization. |
| VJ-25.19 | Library | Restore | Verified | Windows file picker restored an independent script and three recordings. Selection reopened in a new process. See ScriptBackupTests.cs and SPEECH_EVALUATION.md. — No full library snapshot or cloud synchronization. |
| VJ-25.20 | Library | Storage management | Partially Implemented | Local audio entries only • verify storage management |
| VJ-25.21 | Library | Duplicate detection | Verified | Native asset scan found 8 exact groups among 21 recordings. Independent PCM comparison agreed. All 21 WAVs remained unchanged. See DuplicateAudio.cs, AudioRecoveryTests.cs and SPEECH_EVALUATION.md. — None for the exact local comparison. |
| VJ-25.22 | Library | Generation history | Partially Implemented | Local generation history, Bengali search, clock, speed and selection. No shared library. • verify generation history |
| VJ-25.23 | Library | Project recovery | Verified | Restored independent script, audiobook and episode copies. Verified selected edit, chapter order, locked section, turns and masters after restart. See ProductionBackup.cs and SPEECH_EVALUATION.md. — None for these three local project types. |
| VJ-25.24 | Library | Recent projects | Partially Implemented | V6 Home reopens scripts and standalone audio from the local library. • verify recent projects |
| VJ-25.25 | Library | Project archiving | Not Started | Local audio entries only • verify project archiving |
| VJ-26.11 | Developer | Job management | Partially Implemented | Session token and loopback only • verify job management |
| VJ-26.12 | Developer | Job cancellation | Verified | test_real • cancelled long speech, no completed file — None for the tested scope |
| VJ-27.01 | Workspace | Workspace management | Partially Implemented | One local library with a custom name and switchable productions. No multi-user roles. • verify workspace management |
| VJ-27.08 | Workspace | Performance monitoring | Partially Implemented | Current desktop working set and up to 50 recent session jobs. No historic sampling. • verify performance monitoring |
| VJ-27.09 | Workspace | Resource consumption reporting | Partially Implemented | Local audio size by category and aggregate JSON. No billing data or GPU history. • verify resource consumption reporting |
| VJ-27.11 | Workspace | Workspace backup | Not Started | Single Windows account • verify workspace backup |
| VJ-28.06 | Voices | Voice remixing | Research Required | No text-conditioned voice editor |
| VJ-28.07 | Recognition | Forced alignment | Research Required | Need an alignment model and boundary metrics |
| VJ-28.08 | Translation | Live translation | Research Required | Need streaming translation and latency tests |
| VJ-28.20 | Speech | Advanced speech model controls | Research Required | Need independent expressive multilingual weights |
| VJ-28.22 | Privacy | Zero retention option | Research Required | Need ephemeral processing and verified cleanup |
| CORE-01 | Speech | First script and selected take recovery | Verified | InterfaceReview.cs and ProductionTests.cs — None for two original readings, project switch, pair and WAV after a clean restart. A crash during file creation is outside this check. |
| CORE-02 | Speech | Saved sample integrity and playback fallback | Verified | ParagraphReview.cs and ProductionTests.cs — Applies to missing, invalid and known substituted speech WAVs. Older WAVs without a recorded identity cannot be authenticated. |
| PRIV-01 | Voice rights | Legacy recording reuse and export restrictions | Partially Implemented | InterfaceReview.cs and ProductionTests.cs — Withdrawal blocks fresh reference use and raw export. Audit prior checkpoints and separate dataset copies independently. |
| BD-01 | Bangladesh | Dates, time and local currency speech | Partially Implemented | test_bangla_text.py and SPEECH_EVALUATION.md — Five prices passed Tiny Swara and Zipformer checks. Regional listening and broader date and money cases remain. |
| BD-02 | Bangladesh | Bengali names and regional vocabulary | Partially Implemented | Existing project rules need a licensed, reviewed pronunciation corpus. |
| BD-03 | Bangladesh | Bangladeshi Bengali listener evaluation | Blocked | Independent authorized native listeners and evaluation material required. |
| BD-04 | Regional voices | Division and district discovery independent of variety | Partially Implemented | Eight divisions and 64 districts are searchable. Complete accessibility and selection tests. |
| BD-05 | Regional voices | Sylheti corpus and evaluation partitions | Research Required | Obtain licensed speakers and keep held-out speakers separate from training. |
| BD-06 | Regional voices | Regional model registry and evidence of authenticity | Blocked | Require independent native-speaker evaluation for each claimed variety. |
| BD-07 | Regional voices | Community contribution permissions and withdrawal | Research Required | Review terms, purpose restrictions, consent retention and withdrawal before collection. |
| MUS-01 | Music | Offline music model selection and installation | Research Required | Qualify original generation, weights, license, output rights and memory use. |
| REL-01 | Windows | Physical accessibility and input | Blocked | Live Bengali IME, Narrator, high contrast, larger text and high DPI on Windows. |
| REL-02 | Windows | Offline install, upgrade and recovery | Partially Implemented | Verify on a clean machine. Review runtime redistribution before release. |
| REL-03 | Windows | Resource-aware local inference | Partially Implemented | Check low memory, acceleration loss and CPU fallback with compatible packs. |
