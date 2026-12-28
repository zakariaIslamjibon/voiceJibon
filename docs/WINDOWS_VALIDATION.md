# Windows verification · native media tools

## Native phrase comparison · 29 December 2026

Two isolated Windows sessions and their restarts exercised Create pair with the original script below. The final session produced 80,313 and 67,973 frames for Tiny Swara F with Piper, and 75,302 and 54,802 for Tiny Swara M with Piper. A omitted phrase rules and B used the saved spellings. The draft, 1.00× speed and 180 ms sentence pause matched. A muted transport advanced during Play A and Switch takes. No human listening score is implied.

An unchanged preview and invalid spelling disabled comparison. The previous comparison remained stored until Save pair. Adjusting the pause during the first render kept A, skipped B and preserved the saved pair. After a cold restart, the stored pair passed both audio hash checks. The exported male B samples matched the selected take exactly. Clearing the rules preserved that recording. Separate isolated tests restored the rules across databases and rejected invalid or duplicate phrase entries. No private profiles participated.

## Per-script Bengali readings · 29 December 2026

Release build passed with zero warnings and errors. The .NET run passed 412 tests and skipped one optional feed check. The isolated native phrases and phrases-restart routes used a separate Core Voice library. They checked example insertion, invalid input, cancellation, clearing, script switching, both original voices and reopening the saved project in a new process. The original mixed text and pronunciation rules survived. The selected male WAV after restart matched the saved take sample for sample.

The synthetic script was “আজ coffee shop থেকে small cup নিয়ে আসুন।” with readings “কফি শপ” and “স্মল কাপ”. At 22,050 Hz the female and male results had 67,973 and 54,802 frames respectively. Their lengths matched directly entered Bengali controls. This does not imply that successive model renders have identical samples. The earlier mixed controls had 79,837 and 77,094 frames. See [recognition results](SPEECH_EVALUATION.md). All audio and the native dialog capture remain local.

## Workspace discovery, takes and captions · 29 December 2026

**Installed models.** Two isolated Windows sessions used five offline packs, five sample previews and no MMS pack. Category cancellation, multiple tags, mixed narrator selection and three real readings passed. The first run produced 9.760 s, 6.866 s and 8.625 s for Calm, Lively and Storytelling. The final comparison cards rendered two measured waveforms. That run produced 9.702 s, 6.924 s and 8.567 s. These are individual renders. They do not establish listener preference, a shared English speaker with the Bengali voice or regional authenticity.

The native project history returned zero for a missing query and three for a Bengali fragment combined with date and narrator. Selecting A and B changed the stored project selection. Cancelling the filtered narrator picker kept the take. Cold restart recovered script, categories, style, narrator and all three takes. Selected WAV sample identity matched after restart.

**Isolated interface checks.** Exercised the ten main routes in light and dark at 1920×1080, 1366×768, 904×711, 624×451 and 624×351. Tested the compact navigation, two Bengali lines above the dock, draft retention, the search dialog and cancellation of project deletion. The local Music template set its brief and arrangement. A synthetic music-tagged recording survived navigation between Library, Saved and Compose. Star, search, selection and WAV export passed with identical decoded samples. Checked mix render, exact WAV export, split and undo. Edited timed cues survived Back. A recording with captions was found by title. Subtitle search matched one Bengali cue. The subtitle, dubbing and transcript tabs kept the same source.

**Document writers.** CaptionTests checks escaped multilingual HTML, the three-part DOCX package, explicit line breaks, speaker selection, exclusion of local reference identifiers, cancellation and invalid timing. With VJ_TEST_LOCAL_PDF=1, the local Windows writer printed 34 synthetic mixed cues to a temporary multi-page PDF. Windows opened and rendered the first page. The sample included Bengali conjuncts, English, timestamps and a speaker label. This option requires the local Microsoft queue and is off in ordinary CI.

These checks do not cover physical IME interaction, Narrator, Windows high contrast, a missing print spooler under load, user recordings or third-party content. No model, recording, package or screenshot is included in source control.

## Selected speech emphasis · 29 December 2026

In a clean preview library the native editor generated four scripts using installed models, selected 0.500–1.800 seconds at 22,050 Hz, invoked the emphasis button, then checked undo and redo. A cold start restored the four projects and exact new takes. Each exported WAV matched the stored PCM identity. Independent decoding found no sample changes outside frames [11025, 39690), no new full-scale samples and no duration changes.

| Narrator | Total frames | Requested maximum | Measured selection RMS increase |
| --- | ---: | ---: | ---: |
| Tiny Swara F | 89,348 | 2 dB | 1.997 dB |
| Piper | 76,417 | 6 dB | 5.921 dB |
| Tiny Swara F with Piper | 82,421 | 4 dB | 3.971 dB |
| Tiny Swara M with Piper | 77,094 | 4 dB | 3.756 dB |

AudioRecoveryTests.cs covers cross-buffer edges, near-full samples, invalid limits, silence, source substitution, cancellation and private or mismatched projects. This control adjusts level within explicit time bounds. Perceived word stress and automatic text alignment were outside this test.

## Core Voice local edition · 29 December 2026

Launched the normal x64 executable separately from the test harness. Home reached **Engine running** and **Text to Speech** opened on a blank script with **Voice pack installed**, **Reading style** set to **Natural** and speed at 1.00×. No script or recording was added to the user library.

The local x64 build uses an independent application data root. In a separate review build, CoreVoiceReview.cs started with an empty preview library, checked five installed packs without MMS and advanced playback on all five synthetic samples. It cancelled a category change, saved multiple category memberships, filtered the catalog and restored the memberships after restart. Playback ran muted.

The native editor rendered three mixed male takes, checked the standalone pitch setting, changed a preset manually and reset the linked pauses. A cold launch restored the script, narrator, style and selected recording. Preview preferred saved audio over a demo and the selected WAV matched sample for sample. See [timings](SPEECH_EVALUATION.md).

A second isolated library used only synthetic references. After restart the protected profile recovered both sources and generated a mixed take of 9.951 seconds. WAV, AIFF, FLAC and Apple Lossless matched decoded samples. MP3 and Ogg Vorbis passed duration and signal checks. Cancellation and mid-job withdrawal discarded the output. Withdrawal also blocked saved preview. No ordinary library asset was created. These checks do not measure similarity to a person.

## Shared-unit ranges · 28 December 2026

Release x64 built without warnings or errors. Windows passed 377 tests and skipped the optional feed. In a new isolated native library, the project kept original spellings, ৩–৫ km and ২৫–৩০ মিনিট across relaunch. Verified the pronunciation preview, independent second project, selected recording, opt-out and exact exported PCM for all 338073 frames. Correlation with the explicitly written Bengali control was 0.97779. The subsequent ছোট্ট change was tested separately through the local engine.

## Price and project word options · 28 December 2026

Release x64 built with zero warnings and errors. The Windows suite passed 369 with one optional feed check skipped. In an isolated library the native Pronunciation dialog displayed ticket and station-এ as টিকিট and স্টেশনে after applying the two options. Verified saved original script, shared rules, independent second project, selected take after restart and return to bilingual routing. The export matched all 252959 selected frames. Correlation with an independent Bengali control was 0.97317.

A separate synthetic reference run used “BDT ২৫.৫০” and “Take your time.” across a paragraph boundary. Restart preserved the selection. WAV, AIFF, FLAC and ALAC decoded to the source PCM. Ogg and MP3 passed duration and signal checks. WAV contained 219265 frames at 22050 Hz with 5292, 11245 and 5292 gap frames. Cancellation and withdrawal left no staged audio. No personal samples were used.

## Quoted English sentence at a language change · 28 December 2026

After a cold restart the isolated Windows profile with two synthetic references read “Take your time.” followed by Bengali. The editor retained both quotes. WAV, FLAC, AIFF and ALAC passed source PCM checks. MP3 and Ogg passed signal and duration checks. The 219,193-frame WAV at 22,050 Hz contained 5,292, 11,245 and 5,292 zero frames. Cancellation and withdrawal discarded results. Staging held no WAV on exit. An installed-pack test checked zero sentence and paragraph pauses independently.

## Mixed reference phrase control · 28 December 2026

Repeated the mixed private scenario below in a fresh isolated library after the pronunciation adjustment. Confirmed the original text in the editor after generating. All six export tests passed at 9.951 seconds. The WAV contained 219,413 frames with 5,292, 11,245 and 5,292 zero frames at the requested breaks. Cancellation and withdrawal checks passed again. No private WAV remained in staging after exit.

## Mixed private preview and cold restart · 28 December 2026

Ran the isolated preview with VJ_PILOT_REVIEW=1, VJ_MIXED_CLONE=1 and VJ_CLONE_REVIEW=start then restart. Two locally generated Tiny Swara M clips supplied the references. No permissions were selected by default. Duplicate audio and implicit consent were rejected. The profile retained both selections and the Mixed route after a cold launch. Reference and result playback advanced muted.

On the final run, the editor generated a new mixed private take with meeting, BDT ২৫.৫০ and Take your time. The native check matched the selected source digest. WAV, FLAC, AIFF and ALAC decoded to the same PCM. MP3 and Ogg passed signal and duration checks. The WAV contained 220,289 frames at 22,050 Hz with 5,292, 11,245 and 5,292 consecutive zero samples at the requested boundaries. No ordinary library item was added. Cancellation and withdrawal during generation discarded the in-flight results. Access to the saved preview was denied after withdrawal. The private staging area contained no remaining WAV files after exit. This does not assess speaker likeness.

## Price in a mixed Bengali draft · 28 December 2026

The first paragraph contained an English workplace word, গাড়িতে, বাড়ি and চায়ের দাম BDT ২৫.৫০. A second paragraph included quantities and a code. Verified that a missing English pack prevented substitution, pack recovery retained the original draft and the next launch restored its only recording. The separate verifier matched the selected export to all 522,407 source frames at 22,050 Hz and checked pauses of 5,292 and 11,245 frames.

## Mixed Bengali vowel signs · 28 December 2026

The native draft used গাড়িতে and বাড়ি after office, followed by two English phrases and a second paragraph with quoted speed, a hyphenated measure and OTP groups. The missing pack screen kept the draft intact. Restoring the English pack enabled synthesis without creating a duplicate. The next launch retained the original mixed text and selected take. The independent PCM comparison matched 457,467 frames at 22,050 Hz with respective sentence and paragraph pauses of 5,292 and 11,245 frames.

## Twelve short chapters across two restarts · 28 December 2026

In one fresh isolated two-pack profile, use book-begin, book-continue and book-reopen on separate launches. The first launch saved four chapters and locked the first. The test interrupted the fifth after saving and before preview. The second launch restored the original manuscript and assignments, kept those five recordings and created seven more plus one assembled book. Holding the destination open prevented replacement. The previous file and selection survived, and retry succeeded after releasing the handle.

On the third launch Render book reused the verified saved master. Substituting one chapter for the assembled file caused only the master to be rebuilt. The test restored the prior file. The long-book mode of scripts/verify_speech_audio.py checked SQLite integrity, twelve ordered recordings across Bengali, English and mixed voices, both masters and all three exported WAVs. Each matched 1,008,560 frames at 22,050 Hz. The roughly 46-second fixture covers recovery logic. Multi-hour workloads and actual disk exhaustion remain untested.

## Quoted mixed narration · 28 December 2026

The synthetic Windows draft contained “৮০ km/h” and (5 kg-এর). With Piper missing the app saved the draft and produced no substitute. The second launch rendered the mixed script. The third restored the selected recording. The independent export check matched all 442,326 frames and located 5,292 and 11,245 frames of silence at the configured breaks. Separate tests covered paired and malformed quotes, filenames, script positions and unchanged English input.

## Mixed measures with Bengali endings · 28 December 2026

Two fresh test profiles covered missing Piper, saved draft, pack recovery, generation, restart and selected export. The manuscript combined English labels, 1,250.5 কেজির, 1,00,000 মিটারের, ৮০ km/h, 5 kg-এর and a grouped OTP. The first export matched all 442,910 original frames. After adding the code and quantity boundary tests a new generation matched its own 444,010 frames. Each retained 5,292 and 11,245 silent frames at the configured sentence and paragraph boundaries. Exactness compares a saved take to its export. Independent generations may differ in length.

## Saved narrator previews · 28 December 2026

The isolated Release test used 12,000 equal timestamps and 2,048 characters per row. The search visited 3,999 matching original readings before loading the chosen manuscript. No skipped chapter text or tracked entity reached the callback. Cancellation on the thirtieth candidate stopped a possible match. A retry returned the newest eligible sample.

In a fresh native paragraphs review, the second paragraph was cancelled and resumed. Missing files, truncation and a substituted waveform fell back without changing the selected export. The final test added 2,560 unavailable Swara readings, 512 English readings, 512 clone rows and 512 references. Lookup through player start took 284 ms in one local run. This is neither a latency guarantee nor an acoustic measurement.

Run scripts/verify_speech_audio.py audition against that isolated profile. The independent read-only check passed SQLite integrity and matched Retained, Adjacent and AfterAudition against all 41,160 frames of the selected Bengali source. No physical speaker or microphone was evaluated.

## Bengali measures after an English phrase · 28 December 2026

Five fresh launches repeated the two isolated profiles with a grouped inflected measure, speed in km/h and a 5 km sentence. Mixed-missing, mixed-render and mixed-restart produced one selected 381,658-frame export. Independent decoding verified the complete PCM digest and 5,292 and 11,245 silent frames. Loanwords and loanwords-restart retained the option and script, kept the second project independent and exported exactly 180,341 frames. The separately generated control used the fully written Bengali distance and had the same duration and a waveform correlation of 0.97227. Both options could be switched off without replacing the recorded take.

## Grouped numbers and project reading · 28 December 2026

Using a fresh native test library, ran mixed-missing with Swara only. The app explained the missing Piper pack, retained the draft and produced no substitute. After adding the original verified English pack, mixed-render selected one take. Mixed-restart retained the source including 1,250.5, 1,00,000 and the Bengali OTP. The independent mixed verifier matched the original PCM digest and all 323,790 exported frames, including 5,292 and 11,245 silent frames for the requested sentence and paragraph gaps. An earlier build exported 325,918 frames before the join refinement.

In a second isolated library, loanwords and loanwords-restart exercised the pronunciation dialog, both project preferences, an independent control project, relaunch and opt-out. The label and ending preview kept the original mixed script. The selected export matched all 128,156 saved frames. A fresh direct Bengali synthesis had equal length and 0.97285 waveform correlation. Saved audio stayed unchanged when both options were cleared. No owner recordings were used.

## Mixed turn recovery and independent pauses · 27 December 2026

Four launches of a separate Windows preview, using original Piper and Tiny Swara packs. Run the turn, turn-restart, turn-pauses and turn-pauses-restart checks in order. Run the turn verifier in scripts/verify_speech_audio.py before changing the timing, and the timed verifier after the final launch. Keep separate exports outside the private library. An initial attempt inside that library was correctly refused.

Cancelling a replacement preserved playback. Switching episodes during inference saved the late recording to the library without changing either project. The next successful render replaced only the guest. A WAV missing a final 16-bit sample was rejected on restart and the previous selection still exported exactly. The original sections measured 33,792, 96,082 and 54,067 frames. After regeneration the middle section had 96,230 frames. The assembled WAV contained 184,089 frames before and after relaunch.

The speaker control added 150 ms and 350 ms. Fractional samples carried forward, yielding 3,307 then 7,718 silent frames at 22,050 Hz. All 195,114 samples matched independently assembled PCM, including the restored backup and reopened export. Separate turn files contained exactly the unpadded speech. Resetting to zero produced the previous 184,089 samples without another synthesis. No trailing gap was added. Review coverage includes the native slider, not physical-device or listener qualification.

## Mixed narration and pronunciation · 27 December 2026

Five launches across two isolated libraries. In the first, start with Tiny Swara only. Run mixed-missing, provision the approved Piper pack, then run mixed-render and mixed-restart. The missing-pack action opened the required pack. No fallback recording was created. The exact draft, selection and independent pauses survived relaunch. The mixed verifier in scripts/verify_speech_audio.py decoded 240,853 matching frames including 5,292 sentence and 11,245 paragraph frames.

Run loanwords and loanwords-restart with both local packs in a separate empty profile. The English dialog preview kept the typed source, applied the project-only option, left a second project independent and kept two-word English phrases. After restart the loanwords verifier matched the selected WAV against the first hash and all 55,743 stored samples. Disabling the option restored mixed routing without changing the selected recording. See MixedReadingReview.cs. Captures and synthetic audio stay local. Physical speaker and listener checks remain open.

## Bengali titles and measurements · 27 December 2026

The native titles preview used two original projects with 420 ms sentence and 650 ms paragraph pauses. An incompatible mixed request produced no take. The titles-restart preview reopened both projects with their exact selections, pauses and scripts. Independent database and WAV verification found 158,938 and 104,988 matching frames. The two recordings contained exactly two and one sentence gaps of 9,261 frames respectively. No extra gap occurred within the dotted titles or distance abbreviation. See SPEECH_EVALUATION.md for the recognition results.

## Voice Library to editor · 27 December 2026

The library-voice preview used a fresh project store with Tiny Swara and Piper. Generated a mixed take, chose a Bengali voice on incompatible text and confirmed that the disabled action created no take. Review packs for absent MMS opened its setup without installing anything or changing the draft, narrator or audio. Switching back to the installed mixed narrator restored readiness.

A second project used a local pronunciation rule to read the Latin token VJ in Bengali. Compatible with script exposed both Bengali voices. The editor retained its pitch, rate, original text and selected F take while M was chosen for the next reading. Inspected the native earlier-take label and the separate player voice. Switching projects restored both sets of options. The library-voice-restart preview reopened the selected M take and exported both projects. Independent database and WAV checks in scripts/verify_speech_audio.py library-voice found three distinct readings with 81,867 mixed frames, 41,866 F frames and 36,221 M frames. Both selected exports matched exactly. No private profile, new model installation or license acceptance was involved.

## Bengali voice selection with temperature scales · 27 December 2026

The desktop previously counted the C in a temperature as English, preventing a Bengali-only selection. The native temperature preview used just Tiny Swara. Selected Bengali in the language menu and both F and M in the voice menu, then generated the same script containing ৩২°C. The real editor preserved the text and displayed the selected M voice. An English word and an unsupported compound unit still required another choice. The temperature-restart preview reopened the exact script, second voice and selected take. The independent temperature check in scripts/verify_speech_audio.py read the saved database, verified both script and voice identities and decoded 72,677 and 67,032 frames respectively. The exported WAV matched the second take exactly. The first take differed. This covers the editor and its saved selection. Voice Library handoff remains a separate check.

## Original paragraph batches · 27 December 2026

Used isolated Windows preview libraries with Tiny Swara and Piper. The batch30 case checked an empty batch, the expanded settings controls, 30 mixed paragraphs with repeated text and a project dictionary. The progress display showed paragraph 26 of 30 at 83 percent. Cancellation during that paragraph preserved 25 distinct ordered takes, their selection and their PCM hashes. The desktop elapsed time was 14.435 s and its process peak was 272.7 MiB.

Two independent launches used that same interrupted state. The batch30-restart case resumed at 26, kept all 25 and produced five more in 8.222 s with a desktop peak of 238.5 MiB. The batch30-rules case changed the project dictionary and restarted at 1. It kept all previous takes and generated 30 new ones in 21.843 s with a desktop peak of 245.5 MiB. Only the second library contained 55 recordings. Timing excludes app launch. These peaks exclude the inference process.

Both launches restored the ordinary progress label, cleared recovery markers, kept the exact paragraph order and exported the last selected take. Independent database and WAV checks in scripts/verify_speech_audio.py (batch30 and batch30-rules) matched 49,573 and 49,829 frames respectively. Sizes are observations, not fixed model lengths. No full-book, physical power loss or personal reference claim.

## Paragraph recovery across launches · 27 December 2026

Use only the disposable synthetic review build. Run VJ_MEDIA_CHECK=paragraph-gap in a fresh profile with Tiny Swara and Piper. This injects a controlled exception after the second WAV is complete and before the library commit. Preserve the closed profile. Use paragraph-restart on one copy, then run scripts/verify_speech_audio.py paragraph with that preview root. The reopened script, original job IDs, two library items, active project, selected export, unrelated WAV and removal of completed progress all passed.

Use paragraph-damage only on a separate copy of the interrupted synthetic fixture. It retains a backup of the first recording, truncates the synthetic copy and verifies that the pending second recording is recovered before repairing the first. The native recovery hint and selective repair passed. The independent paragraphs suite also passed cancellation, changed audio, playback and export checks. These checks do not simulate a physical power cut.

## Long speech and rate recovery · 27 December 2026

Run the isolated review build with the authorized Piper and Tiny Swara packs. Use separate empty libraries for each first launch. Keep all synthetic recordings and captures private.

1. Use VJ_MEDIA_CHECK=reading, then reading-restart on the same library. Both runs passed. Verified adding, duplicate rejection, renaming, removing, ordering, exact ten-second steps, the original script, selected ID and full export. On the 680 × 480 restart the saved position and jump button were visible before scrolling. Checked the compact capture and larger window.
2. Run scripts/verify_speech_audio.py reading with the preview root. Compared the stored name, sample digest, recording length, target position and decoded file. Use VJ_MEDIA_CHECK=rate and the rate verifier for independent speed measurements in [speech evaluation](SPEECH_EVALUATION.md).
3. VJ_MEDIA_CHECK=paragraphs passed the interrupted batch, changed and missing recordings, failed preview, adjacent selection and earlier take export checks after switching lookup to streamed PCM identity. A worker exit before library commit remains a separate case.

## Voice and Music · 27 December 2026

The [Signature freeze](design/SIGNATURE_WINDOWS.md) records 100 viewport checks and their scale limits. The speech test build used disposable local libraries, synthetic material and authorized installed packs. User libraries and reference voices were excluded. The Windows player ran muted.

- An initially unnamed script survived a rejected request. Two original mixed readings, a project switch, saved comparison, restart, dialog dismissal and export of the older reading retained the same target. See [six decoded outputs](SPEECH_EVALUATION.md).
- In the paragraph run, cancellation retained the completed take. Retry skipped intact recordings, replaced only affected outputs and preserved the old files. Audition skipped missing, truncated and substituted candidates. Previous and Next preserved the active export at the end of the list.
- Conversion began with permission unchecked. Raw reference export was denied. Cancelling withdrawal retained permission. The confirmed action closed the player, kept earlier files and prevented new playback and conversion. Restart retained the withdrawal. Separate dataset grants require separate review.
- History rejected deletion of linked audio. Cancel returned focus and kept the selected recording. Removing a disposable selected take cleared the player, export target, preferences and file. Removing an already missing entry kept the other selection. A second launch restored a staged WAV with a surviving row, preserved the saved pair and left removed rows absent. The review harness exercised the post-confirmation handlers on synthetic entries. Isolated tests also covered database rollback, a locked file, an occupied restore path and a second project.
- The Release build completed without warnings or errors. 247 .NET checks passed and the opt-in release-feed check was skipped. 124 offline Python checks passed with 24 optional checks skipped. Twelve runner checks passed. Five local price cases and two CPU training cases ran separately.

The interrupted final encoder capture was excluded. Verification used the intact earlier synthetic library in a new isolated preview. Physical listening, live IME, Narrator, hardware scaling and clean-machine setup remain open.

## Signature corrections · 24 December 2026

Source f6e55e7 on main. See the [findings and comparisons](design/WINDOWS_POLISH.md). The Windows x64 Release solution built with zero warnings and errors. The interactive development preview was published separately with UI test isolation enabled and automated review disabled. Opening the executable in place produced a responsive voiceJibon window with a Python child and no review folder. The existing preview library checksum matched immediately before and after replacing the binaries.

| Check | Result and limits |
|---|---|
| Regression | 138 .NET passes, 1 skipped live release feed. Isolated Python checks had 32 passes, 9 skips, 1 deselected real-model case and one Starlette deprecation warning. Seven development checks passed |
| Native runs | Final, Support, Voice, Editors, Effects, Timeline, Video, Flows and Polish finished on clean review profiles. 267 native PNG hashes matched the manifest. The previous 262 remain private beside the comparisons |
| Layout | Light 1460 × 970, dark 1280 × 720 and compact 640 × 490 covered 45 primary views, 14 related destinations and a tool grid each. 184 scoped samples had no outer overflow or unnamed buttons under the measured heuristic. Minimum speech at 640 × 360 retained the editor and generation action. Maximize, restore and full screen exercised |
| Scale | Six views × six resolutions from 1280 × 720 to 3840 × 2160 × five divisors from 1 to 2. All 180 outer overflow readings were within one logical unit. The real scale stayed at 100%. The other factors approximate effective sizes only |
| Color | 40 opaque text and surface pairs. Lowest ratio 4.917 to 1. This excludes imagery, selection, composite backgrounds and disabled states |
| Local model | Existing Tiny Swara produced a 3.199 s Bengali reading. The first generation finished while the cancellation dialog was open, changing the initially empty selection. The resulting recording matched the script and voice. Other dialogs retained selection. Exported WAV matched the selected take |
| Editors | Immediate navigation retained final caption, book and podcast changes. Range, trim, fade, exact-frame split, undo, redo, joined PCM, caption transfer and recovery passed. The playback arbitration test used a muted picture. No perceptual quality rating |
| Video | MP4 and MKV output decoded to identical source picture bytes and exact supplied Bengali and English text and times. Changed selection was blocked and an existing output survived |
| Stress | A 16,319 UTF-16 unit script and Bengali title survived save and reopen in 720 ms. Opening 200 synthetic scripts returned in 327 ms. The matching search isolated record 117. Twelve page visits and four theme changes took 1,320 ms. Working set samples were 255.4, 264.3 and 320.7 MiB. These include fixture data and captures, with no long-run leak conclusion |
| Startup | One concurrent instrumented run reached a visible callback at 3,576 ms, interactive callback at 5,955 ms and healthy review entry at 8,761 ms. The idle sample was 217.9 MiB. These are individual observations under load |

Run `scripts/check_signature.py` against the assembled local evidence. Retain physical multi-monitor DPI transitions, Windows text scaling, live high contrast, Narrator, reduced motion, physical Bengali IME, microphone, native picker and complete pointer and keyboard journeys as manual work. Simulated dimensions and text injection cannot establish those results. There is no accessibility certification or new model qualification.

## Signature Windows review · 23 December 2026

Source b3e6621 and 96ed22f on codex/signature-native-pilot. See the [design record](design/SIGNATURE_WINDOWS.md), [inventory](FEATURE_MATRIX.md) and local output/ui-final/Validation. Review runs used new profiles, synthetic media and existing local packs. No physical microphone input, new training or downloads. The final interactive app was separately published with VoiceJibonUITest enabled for data isolation and VoiceJibonDesignReview disabled. A direct launch in place showed a responsive voiceJibon window, separate library.db, Python child and no review folder. The executable needs the existing development environment.

| Run | Result |
|---|---|
| Release x64 | Solution build 0 errors and 0 warnings. 138 .NET passes, 1 skipped live release feed. Standard and interactive publish paths checked separately |
| Isolated checks | 28 Python passes, 7 skipped, 2 deselected, one warning. 7 development queue tests passed separately |
| Native automation | 09 final, support, editors, video and flows. 08 voice, effects and timeline retained from the preceding pass. Each has a completion marker. Private output includes 262 PNGs and their hashes |
| Layout | 45 workspaces, 14 additional routes and the tool grid in three presentations. 184 outer bounds and button samples including first and maximized states. Zero flagged outer overflows and zero unnamed buttons under the scoped heuristic. This does not measure every nested control |
| Static color checks | The five main text tokens on four surfaces in light and dark produced 40 ratios. Minimum 4.97 to 1 for light accent on rail. No compositing, antialiasing, focus outline or contrast-theme claim |
| Resize | 6 tools × 6 dimensions × 5 factors = 180 samples, zero reported outer scrolling widths. Create speech, Timeline, Flows, All tools, Video Studio and Subtitle editor. Requested 1280×720, 1366×768, 1600×900, 1920×1080, 2560×1440 and 3840×2160 divided by 1, 1.25, 1.5, 1.75 and 2. Actual client sizes ranged from 624×351 to 1924×1091. Windows limited the larger requests. Actual scale was 100% throughout |
| Speech | Bengali survived navigation. Mixed text rendered. The rejection state used a review-only injected failure. Existing Tiny Swara rendered a selected 3.199 s take, then a faster reading. Selected WAV PCM matched. No quality rating |
| Dialogs and library | Seven final dialog captures. The cancellation question defaulted to Keep running. The first job completed during this interaction, changing the selection from none to its new output. The other six reported preserved selection. All seven reported route and focus restoration. Search, five rail menus, project menu, bilingual collection save and filter, batch and caption dialogs and full screen return exercised |
| Editing | Tested inspector collapse and range retention, independent fades, locked movement and keyboard alternative, sample boundary split, undo, rejoin, recovery, caption transfer, typed tracks, effects and source preservation. The split and rejoined PCM matched. Bilingual subtitle edit saved |
| Picture | Windows opened synthetic video and accepted a seek to 40%. Checked permission and selection guards and collision protection. Re-decoded the latest bilingual MP4 and MKV. All picture frames matched the source in YUV420p, both subtitle texts and all four boundaries per language matched to the millisecond |
| Voice and creative | District list selection survived map toggle. Guided and advanced practice, evaluation and versions exercised. 23 creative checks included version retention, dimensions, blocked generation, agent separation and port ordering. Documentary scenes retained narration. Canceling an audio flow left no output, replay reproduced PCM, rendering one effect kept the chain and source |
| Performance | Final instrumented run during concurrent checks recorded 13.837 s to healthy review entry and a 211.5 MiB idle sample. This is a single observation with instrumentation and competing processes |

After assembling the private evidence, run `python scripts/check_signature.py` from the checkout. This checks the PNG manifest, run terminators, view IDs, outer bounds, button heuristic, resize coverage and static theme pairs. Review interaction outcomes separately.

Inspected native renders across all destinations, then rechecked changed editor, dialog, menu and compact views. Moved narrow header actions below long titles, waited for monitor initialization in captures, saved changes during text updates and quantized cursor splits against the absolute sample boundary. The final PNG collection includes crops and intentionally empty, loading, unavailable and validation states.

A physical 4K or mixed-DPI desktop, alternate Windows scaling, system text enlargement, Narrator, a real contrast theme, live Bengali IME composition, microphone capture, complete pointer drag coverage and all OS picker paths remain open. Large text samples and programmatic keyboard alternatives provide partial evidence. No full WCAG conformance claim.

## Selectable video captions · 23 December 2026

Release passed with zero warnings and errors. Desktop 132 passed, one live release feed test skipped. The isolated text test rejected overlap, markup and captions beyond the picture. The VJ_MEDIA_CHECK video harness now also saves two original Bengali and two manually supplied English cues. The Windows view exposed both choices. The harness supplied the chosen tracks directly to the export service. Reviewed the native control state. The operating system folder picker and final button sequence were outside the automated run.

Re-extracted each stream to SubRip for comparison. The text and both timestamp pairs, 0.125–2.350 and 2.400–5.100 s, matched exactly in both outputs. The MP4 used mov_text and the MKV used SubRip. Both retained all 130 original frames and decoded to 114,660 audio samples. No automatic translation assessment. Private evidence and synthetic outputs are in output/media-validation/video-02. See [guide](MEDIA_WORKFLOWS.md).

## Video Studio soundtrack replacement · 23 December 2026

The Release solution build succeeded with zero warnings or errors. Desktop 131 passed, one live feed skipped. Isolated checks covered reordered packet timestamps, missing timing, invalid start, paths, pre-cancellation and selection mismatch. The native Windows scenario checked required permission, extraction, two containers, a changed player selection and existing file protection. The synthetic test supplied paths and grants directly. Reviewed four captures across light and dark layouts.

Use VJ_MEDIA_CHECK set to video with the isolated test publish below. Under fixtures, use the synthetic two-cue Bengali dub as dub.wav and an original 480 × 270, 25 fps, 5.2 s FFmpeg testsrc2 pattern with a 440 Hz tone as নদী.mp4. The source used MPEG-4 Simple Profile, no B-frames and AAC. No external recordings are required.

An initial shortest-stream export ended decoded MP4 audio 996 samples early. Reading presentation timestamps and sizing the audio to the video fixed the discrepancy. All 130 decoded YUV420p frames matched the source byte for byte in both containers. Both decoded tracks contained 114,660 mono samples at 22,050 Hz. The MKV matched all 114,250 dub samples and added 410 zeros. The MP4 AAC was lossy, with a normalized waveform dot product of 0.99588. This measurement does not establish perceptual quality. See private output/media-validation/video-01. Coverage is limited to the tested source. Other codecs, nonzero starts, long material, picker interactions, mid-export cancellation and player interoperability require further work.

## Previous mix recovery · 23 December 2026

Release passed with zero warnings and errors. Desktop 129 passed, one live feed skipped. A separate database reopen test covered malformed current JSON, failed stale writes, invalid ranges, missing sources, Bengali recovery names, discard validation and usage tracking. Both the current mix and one previous list are saved together.

The Windows timeline harness now writes an invalid current list to its isolated synthetic profile only. It opened Previous mix, invoked Recover as copy and activated Create copy on the native dialog. The recovered project used a different ID. The unreadable list remained untouched. The recovered WAV matched the original ramped render byte for byte. Reviewed the warning, dialog and resulting project. Evidence under output/media-validation/timeline-04 includes the earlier range and caption checks. No power loss, corrupt database, physical drive recovery or destructive dialog was tested.

## Music and effects tracks · 23 December 2026

The native effects scenario added the saved rain from Sound effects and a generated pitched chime tagged as Music. The sample exercises music classification only. The saved adjustment of -12 dB on the first track and 0.46 s delay on the second survived navigation. The selected arrangement and WAV export had identical PCM. Compared all 88,200 frames against independently summed and delayed inputs. Maximum absolute difference was below two signed 16-bit quantization steps. Reviewed the track list and compact picker. Local outputs are under output/media-validation/effects-02. Release build passed, desktop 128 passed and one skipped.

## Captioned mix · 23 December 2026

The same native timeline run now creates independent synthetic original and English cues. After undo restores the two parts, Include captions and Render mix open the result in Subtitle editor. The Bengali cue crossing the split stayed intact with its label. The second cue stopped at the end of the audible range. Exported SRT intervals were 0.173–1.346 and 1.846–2.436 seconds. The original transcript stayed unchanged. The rendered PCM matched the ramped audio-only mix. Inspected the compact choice, render control and editor. Local evidence is in output/media-validation/timeline-03. Release passed with 128 desktop tests and one skipped. Added coverage of solo, mute, overlaps, invalid or missing cues, English-only results and removed voice IDs.

## Developer API and Integrations · 23 December 2026

Release solution build passed with zero warnings and errors. Desktop 126 passed, one live feed skipped. Isolated engine 28 passed, seven skipped and two deselected with the same Starlette warning. Two separate model tests passed for English Piper and Bengali Tiny Swara M. The male voice now resolves the shared swara pack. The request reader rejects unsupported actions, voices, additional fields, profile references, invalid speed, blank text and invalid pause.

Use the same isolated preview flags as below with VJ_MEDIA_CHECK set to developer. No model is needed in this profile. Health and schema took 54 ms in the first capture, 13 ms on refresh. Five HTTP operations were listed. The filter reduced them to the health operation. The saved JSON matched the regenerated 0.2.1 [local schema](openapi.json) structurally. test_saved_openapi_matches_local_engine checks future drift. Five native captures covered normal and compact sizes, the English interface, Bengali text and restored in-window draft. Save paths were supplied directly.

Used the resulting request file with the [source CLI](Python.md) in a separate synthetic model environment. Tiny Swara M produced a 22,050 Hz WAV with 45,761 frames, 2.0753 seconds, peak 30,098 on the signed 16-bit scale and RMS 0.1230. Output and request are private under output/media-validation/developer-01. No remote client, personal profile, operating system picker or listening evaluation was involved.

## Fades and volume automation · 23 December 2026

Release passed with no warnings or errors, 123 desktop checks passed, one live feed check skipped. The four envelope cases checked every one of 88,200 rendered samples against the expected linear amplitude within 0.0001. Cuts inside fades failed. Additional constant-signal tests checked both directions of a linear dB ramp, its midpoint, source-relative trimming, locks, invalid curves and reloaded split and joined outputs.

The final native timeline run selected 0.175 s fade-in, 0.31 s fade-out and a -16 dB end adjustment using the controls. Split at 0.72883 s, undo, redo, navigation, join and clear ran with the synthetic Bengali recording. Whole, redo, parts, saved and joined WAVs matched byte for byte. Clearing and undoing the ramp matched the earlier independent-fades-only mix. Source PCM remained unchanged. Inspected the light and compact automation controls. Use VJ_MEDIA_CHECK set to timeline as below. Private files live under output/media-validation/timeline-02.

## Sound effects · 23 December 2026

Release build with zero warnings and errors. Desktop 118 passed, one live feed skipped. ProductionTests checks the six preset renders, nearest-sample length including 0.25 and 30 seconds, peak bounds, repeated and different variations, three loop boundaries, invalid controls, cancellation and existing file safety.

Use the isolated build instructions below with VJ_MEDIA_CHECK set to effects. No fixtures or model packs required for this path. The final Windows run entered the harness in 5.873 seconds and sampled 209.0 MiB idle. Invoked Create sound, verified a four-second rain loop, advanced muted playback and exported it. The same WAV was imported and classified. Generated and exported a 1.75 second chime. Each exported file matched the PCM of its selected source. Filtering and reusing the earlier settings reselected the original track, then Timeline and Studio opened with that selection. Inspected four captures in the two sizes. The harness provided the import and export paths. No OS dialog coverage or perceptual loop rating is implied. See local output/media-validation/effects-01.

The renderer needs no added package or weights. Six procedural sounds are available. No free-form text inference or broad effects catalog was tested.

## Timeline sample checks · 23 December 2026

The follow-up Release build passed with 111 desktop checks and one live test skipped. Four synthetic audio cases compared the bytes of trimmed, split and rejoined WAV renders at varying offsets, gains and independent fade lengths. Rejected illegal cuts, locks, mismatched settings and gaps. Older symmetric fades still load.

Use the isolated build instructions below with VJ_MEDIA_CHECK set to timeline. Only the synthetic নদী.wav fixture is needed. The app invoked Split clip, Undo, Redo and Join next through WinUI automation peers, reopened the mix after navigation and checked the protected source link. The original mix, split mix, reopened mix and joined mix produced identical PCM and identical WAV files. The source PCM was unchanged. Inspected three captures including the dark compact join control. The local run is under output/media-validation/timeline-01. No cut inside a fade or arbitrary media merge is supported.

Windows x64 · 23 December 2026 · codex/signature-native-pilot · ac44c09 through 3379732. See [local workflows](MEDIA_WORKFLOWS.md), [inventory](FEATURE_MATRIX.md) and [remaining checks](KNOWN_LIMITATIONS.md).

## Regression

- Release solution build with --no-restore passed with zero warnings and errors. The desktop suite passed 106 with one live feed check skipped. Coverage includes malformed input, locked ranges, missing sources, canceled export, multiline text, mix rendering and local usage. Seven development tests passed. Ruff passed for the audit generator and engine.
- Isolated Python run without model variables, excluding test_speaker.py and tests matching train, real or swara_worker. 26 passed, six skipped, two deselected. Starlette raised an httpx deprecation warning.
- Separate CPU run with the local models enabled. Five speaker tests passed in 30.97 s. The model case used synthetic Piper recordings for training, held-out output, changed and matching resume data, a second epoch, backup, cancellation and trained inference.

## Native execution

Six isolated Windows sessions informed corrections. The last media run recorded 35 views, including the light 1314 × 921 and dark 624 × 481 layouts at 100%. Body bounds and horizontal scrolling checks passed. Reviewed the captures. The dashboard count label was subsequently corrected for singular counts and the release build and desktop tests repeated. Startup to the healthy test entry took 6.319 s with a 209.3 MiB idle sample on this machine. These are individual observations.

- Two synthetic Bengali recordings transcribed in 2.566 s via Zipformer. The English translation was unrelated to the morning sentence, with the original retained separately. A keyboard-focused cue accepted programmatic Bengali and English lines, autosaved and survived SRT, WebVTT and timed JSON round trips with Bengali filenames. Plain text export also ran. Checked muted play progress.
- A corrected two-cue Bengali dub took 1.139 s and matched the source duration within 0.05 ms. Opening the original captions retained the selected dub. OpenVoice V2 conversion changed the PCM and produced non-silent audio.
- A second chapter rendered while retaining the first take. A scripted Piper and Tiny Swara episode and a trimmed two-track mix with a locked clip rendered locally. Aggregate export excluded personal references.
- Three synthetic Bengali Tiny Swara recordings exercised a real 22,816-parameter OpenVoice decoder update. One epoch took 15.223 s and saved a held-out report. Tiny Swara M read the same test sentence for reference-only and fine-tuned renders. Both had signal, differed in bytes and left playback disabled for the checkpoint. No human quality conclusion.

## Reproduction

Publish src/VoiceJibon.Desktop with -c Release -r win-x64 --no-restore -p:VoiceJibonUITest=true -p:VoiceJibonDesignReview=true -o followed by a fresh isolated repository-local path. Use approved local pack files for OpenVoice V2, Tiny Swara, Piper English, Bengali Zipformer and Whisper Tiny under preview-data/voiceJibon/models. Supply the synthetic V9 fixtures under fixtures. Copy base1.wav and base2.wav as নদী.wav and সকাল.wav, reference0.wav as reference.wav and keep base1.wav, base3.wav and base5.wav by name.

Set VJ_PILOT_REVIEW and VJ_MEDIA_CHECK to 1 for this preview process only. Run voiceJibonPreview.exe and check preview-data/voiceJibon/review/checks.txt for Finished media checks. See MediaDeskChecks.cs. This harness supplies fixture paths and synthetic grants directly. It exercises native controls and real services without clicking every menu, picker or permission dialog. It must never target a personal profile. Private results are retained under output/media-validation/desktop-01 outside Git.

## Archive · Windows validation · Signature V9

Windows x64 · 23 December 2026 · 44c7c01 and c13d34c on codex/signature-native-pilot, after V8 approval at 262521c. [User guide](INSTANT_VOICE_CLONING.md) · [model comparison](VOICE_MODEL_COMPARISON.md) · [open checks](KNOWN_LIMITATIONS.md)

## Build and isolated regression

- dotnet build VoiceJibon.sln -c Release --no-restore succeeded with zero warnings and errors. dotnet test tests/VoiceJibon.Tests -c Release --no-restore passed 94, skipped one live release feed and failed zero. DatasetTests includes the additive profile migration, private staging, stale and revoked permissions, protected restart, edits, deletion and exact scopes. Existing tests cover malformed or unsupported input, duplicate PCM and rollback.
- With VJ_MODELS and VJ_ROUNDTRIP unset, python -B -m pytest ai-engine -q --ignore=ai-engine/test_speaker.py -k "not train and not real and not swara_worker" passed 26 with six skipped, two deselected and one Starlette test-client deprecation. The failure and fallback cases use isolated substitutes. No physical provider outage was induced. python -B -m unittest scripts.test_development passed seven. Ruff passed. See [dependency review](Audit.md).
- The working ledger retained all 489 requirements. Ten voice entries gained scoped evidence. Four became partial. Totals are 7 verified, 189 partial, 271 unstarted and 22 under research. The inventory retains 45 workspaces and 45 supporting views. ID 07 brings native destinations to 17.

## Real desktop and local inference

| Exercise | Evidence |
|---|---|
| Profile isolation | Fresh instrumented WinUI 3 build, empty SQLite store and installed verified packs. Two original Tiny Swara M speech renders used different words from the first test script. No personal recordings or training. |
| Creation | Native controls started with no ownership or purposes selected. Imported two Bengali-named WAVs into a new private collection and confirmed it. A second saved collection with redistribution permission exercised the dataset entry, two selected references and subsequent exports. |
| Transport and rights | Seek to 1.2 seconds, playback and pause advanced the sample clock. Duplicate and missing confirmation were rejected. Inspected the expired state. Another fresh profile without packs showed recovery. |
| Preview | The first Bengali script produced a conditioned preview in 3,699 ms. Original and output clocks advanced on muted playback. Saved the protected card and preview. No ordinary media asset appeared. |
| Cold restart | Restored the card ID and Bengali name, played and paused the protected preview, opened Voice library and used that profile in Text to speech. The third script produced a new private selection in 3,879 ms. |
| Export | The harness supplied a destination to the native export method. WAV 238,450 bytes and FLAC 125,074 bytes matched selected PCM after decoding. MP3 22,109 bytes and Ogg 32,005 bytes decoded with signal. All four measured 5.404 s. The system save picker was outside this run. |
| Interruption | Cancelled one active private job. During another active job withdrew through a linked copy. Both left no accepted preview. Saved playback was denied. Ordinary assets and abandoned staging were empty after the run. |
| Layout | 52 measured root views from 624 × 481 to 1920 × 1032 at 100% scale showed no horizontal overflow. One additional missing-pack capture brings the review to 53 PNGs. Compact light and dark, maximized samples, Ctrl+K and keyboard focus were exercised. Root measurements cannot exclude every child clipping issue. |
| Readability | Secondary text contrast calculated against the light and dark surfaces was 5.53:1 and 10.90:1. Lowest sampled status ratios were 5.24:1 and 9.70:1. Symbols and labels accompany color. Contrast themes, Narrator, high DPI, larger text and live Bengali IME composition remain open. |
| Timing | Process to healthy review entry 6,356 ms initially and 4,214 ms on restart. Native idle samples 215.0 and 215.1 MiB. These are individual observations. |

## Independent model run

AMD Ryzen 5 2600, 12 logical processors, 23.9 GiB RAM. NVIDIA GeForce GTX 1650, 4,096 MiB VRAM, driver 621.47. The worker used two generated Bengali references. Timings exclude reference creation. RSS was sampled roughly every 200 ms plus monitoring overhead. CPU time sums process user and system time across threads. The first case also generated a separate unconditioned comparison outside its render timer.

| Case | Characters | CPU render s | Audio s |
|---|---:|---:|---:|
| Morning by the river | 56 | 2.828 | 5.178 |
| Introduction | 40 | 2.218 | 3.692 |
| Friday meeting | 69 | 3.047 | 5.404 |
| Temperature, Bengali digits and English | 35 | 3.203 | 3.501 |
| Eight divisions | 66 | 3.782 | 7.227 |
| English | 52 | 3.235 | 3.611 |
| Four repetitions of three passages | 775 | 28.235 | 71.240 |

CPU run 47.23 s wall, 141.48 core seconds, 548.7 MiB sampled peak RSS and 112.0 MiB final. DirectML converter with CPU reference encoder and speech synthesis ran only the first script. Render 6.969 s for 5.167 s of audio, no fallback. Run 8.00 s wall, 9.58 core seconds, 430.7 MiB peak and 357.1 MiB final. System-wide GPU memory first and peak 742 and 978 MiB. Other applications contribute. The two runs generated their own reference clips and differed in duration. Keep CPU as the default. Cleared model caches do not imply all native allocator memory is immediately returned.

All seven CPU results contained signal at 22,050 Hz. No decoded sample exceeded 99.5% of full scale. The benchmark's rms field is standard deviation, equivalent to AC RMS. The first converted waveform differed from the plain source. Bengali Zipformer read back scripts 1, 2, 3 and 5 with zero normalized word edits across 36 words in each of the source and converted sets. The mixed number example, English and long passage were excluded from this readback. No human judgment of pauses, word stress, rhythm, accent, speaker match or naturalness was made.

## Reproduction and local evidence

1. Use a local environment with verified tone, swara and en packs. Point VJ_MODELS to that model folder. Run python -B -X utf8 scripts/check_conditioning.py NEW_PRIVATE_FOLDER with VJ_ACCELERATION unset. For a separate DirectML run use VJ_ACCELERATION=gpu and another fresh folder on an equipped machine. Check the reported device. For readback, install the approved asr_bn pack, unset VJ_ACCELERATION and pass the existing CPU folder followed by --readback. Keep all outputs private.
2. Publish a fresh Release build with VoiceJibonUITest=true and VoiceJibonDesignReview=true into a disposable directory. Use only a blank preview-data/voiceJibon profile. Copy the seven verified source and converter files into its models directory. Place the two generated references beside the executable in fixtures as সকাল.wav and নদী.wav respectively. Set VJ_PILOT_REVIEW=1 and VJ_CLONE_REVIEW=start only for that process. Wait for Finished V9 initial in review/checks.txt. Close and relaunch the same isolated build with VJ_CLONE_REVIEW=restart. That run withdraws the fixture grant. Never point the harness at personal data. Repeat start on a new profile without packs for the missing-model state.
3. Local originals under output/screenshots/native-v9, output/reports/native-v9 and output/audio/native-v9 remain excluded from Git. The 29-page owner PDF and its local SHA-256 record were checked. Every page was rendered and visually reviewed. Poppler logged missing display fonts for unrelated font families. English text and the captured Bengali content remained legible.

## Archive · Windows validation · Signature V8

Windows x64, 23 December 2026. Phase 4C.1 at 32efc46 includes private storage from 1be4928. [Scope](DATASET_MANAGER.md) and [open checks](KNOWN_LIMITATIONS.md) apply. The owner review is local at output/pdf/voiceJibon-native-ui-review-v8.pdf.

| Check | Observed result |
|---|---|
| Release | dotnet build VoiceJibon.sln -c Release --no-restore succeeded with zero warnings and errors. Separate instrumented WinUI preview used a blank profile. |
| Isolated desktop | dotnet test tests/VoiceJibon.Tests -c Release --no-restore passed 90, skipped one live release feed, failed zero. Eleven tests in DatasetTests.cs. |
| Persistence | Migrated an isolated prior database with a Bengali preference and existing item. No pending migration. Read back a Unicode name, notes, transcript, stable IDs and matching playback PCM. Rejected stale writes. Preserved original WAV bytes. |
| Policy and interruption | Incomplete, future, expired and withdrawn grants and combined unauthorized purposes were blocked. Tests exercised rollback, cancellation, active staging leases, cleanup after interruption and grant changes across copies. No real model job ran. |
| Private media | Store tests covered archive, restore, replace, remove, deletion with shared history and the final unshared purge. A damaged same-size blob, missing media, corrupt source, wrong recovery and duplicate batch were rejected. |
| Native walkthrough | Two generated six-second tones imported together. A muted WaveOutEvent advanced and paused. Transcript, removal, deletion, withdrawal and history dialogs were captured and dismissed. Cancel had focus for destructive confirmations. Store withdrawal affected both copies linked to one grant. A deliberately missing test blob was flagged and restored. No private items or takes appeared in the ordinary library. A separate public tone tested the short editor. |
| Interactive checks | Ctrl+K navigation, Tab focus, Bengali name and description entry, picker cancellation and WAV import, transcript editing and incomplete permission validation. On the final cold restart the draft reopened at step two. Back showed the saved description. A separate collection retained the edited Bengali transcript. Text was inserted via desktop automation. Live IME composition remains open. |
| Desktop sizes | 44 PNGs, including five dialogs. 38 root-bound samples at scale 1.0 ranged from 624 × 351 to 1920 × 1032. All had zero horizontal scroll and the measured body stayed within the root. Reviewed light and dark, compact and maximized. Explicit workspace sizing corrected a clipped maximized action column. Shorter labeling and flexible field height fixed compact permission input. The shortest player-open editor displayed two complete Bengali lines. |
| Timing | One instrumented session reached the review entry at 6750 ms from process start. Idle sample 219.8 MiB. Library navigation and synchronous layout took 27.9 ms excluding asynchronous loading. This is a single sample, with no performance guarantee. |
| Regression | Isolated engine tests passed 24, skipped six, deselected two with one Starlette deprecation. Seven development tests passed. No model inference or training test. Mixed eligibility passed policy tests only. |
| Coverage | ID 13 brings Signature to 16 of 45. Nine existing partial entries in group 10 have new evidence. Totals remain 7 verified, 185 partial, 275 not started and 22 researching out of 489. No promotion based on capture alone. |

## Reproduce the local review

Publish src/VoiceJibon.Desktop in Release with VoiceJibonUITest=true and VoiceJibonDesignReview=true to a fresh private directory. Set VJ_PILOT_REVIEW=1 and VJ_DATASET_REVIEW=1 for just that process. Use a blank preview-data profile only. The harness creates synthetic WAVs and removes one of its private test rows for recovery. Inspect review/checks.txt through Finished dataset review and review layout-v8.csv, measurements.csv and the PNGs. Relaunch the same preview without flags for interaction checks. Do not use personal profiles or recordings.

The isolated Python command was python -B -m pytest ai-engine -q --ignore=ai-engine/test_speaker.py -k "not train and not real and not swara_worker" without VJ_MODELS or VJ_ROUNDTRIP. Development checks used python -B -m unittest scripts.test_development. The local evidence directories are output/screenshots/native-v8 and output/reports/native-v8. All 18 PDF pages were rendered and inspected. The PDF renderer logged missing display fonts for unrelated families. English text and the native Bengali captures displayed correctly.

## Archive · Windows validation · Signature V7

Windows x64 WinUI 3. Application checkpoint 3d5bf49 and final short-window adjustment 7b56a62. The V6 archive below preserves earlier evidence. Review the [open checks](KNOWN_LIMITATIONS.md) and [proposed source workflows](PHASE_4C_DESIGN.md).

## Reproduction boundary

Use the Release build and isolated tests separately from installed-model validation. For native capture publish the desktop with VoiceJibonUITest and VoiceJibonDesignReview true to a **new private folder**. Only use a blank preview-data profile and verified local Tiny Swara and Piper LJ Speech files. Set VJ_PILOT_REVIEW=1 and VJ_PHASE4B_REFINEMENT=1 for that preview process. It creates temporary projects and deliberately removes its own newly imported copies to test recovery. Never run against a personal profile. No microphone use, private reference material, downloads or training are needed.

| Check | V7 result |
|---|---|
| Release build | dotnet build VoiceJibon.sln -c Release --no-restore succeeded with zero errors and warnings. This was a local build only. |
| Desktop regression | 79 passed, one live release-feed skip. Seven new recovery cases cover matching WAV, staged copy isolation, link and overwrite races, invalid input, cancellation, protected media and app-private sources. |
| Isolated Python | 7 development checks passed. Engine passed 24, skipped 6 and deselected 2 with test_speaker.py excluded and the filter 'not train and not real and not swara_worker'. Starlette emitted a test-client deprecation. |
| Native surface | 51 WinUI PNGs including three active dialog captures. Final pass measured 2,656 ms to the first visible callback and 4,334 ms to interactive callback. Working set was 210.4 MiB at the post-health idle sample. These are single preview observations, without a performance guarantee. |
| Compact behavior | Two initial issues were reproduced. Row controls were cut off at 624 x 451 DIP and the first line was obstructed at 624 x 351 DIP. Tighter gaps and an adaptive dock now expose the first action at 451 DIP. At 351 DIP title and editing tools move into the expander, one full Bengali line fits and longer content scrolls. |
| Windows sizing | 360 probes across All tools, Quickstarts, Create speech, Projects, Asset library and Generation history, each with and without the shared player. Measured dock height agreed with selection in all rows. No horizontal excess in the outer scroll viewer. The smallest positive content viewport height was 143 DIP. These measures cannot exclude every inner clipping or keyboard issue. |
| Physical versus simulated | Rasterization scale 1.0. Maximized client 1,920 x 1,032 DIP. Light and dark compact views captured. Requested 1,280 x 720, 1,366 x 768, 1,600 x 900, 1,920 x 1,080, 2,560 x 1,440 and 3,840 x 2,160 divided by 1, 1.25, 1.5, 1.75 and 2. Measured client range 624 x 351 to 1,924 x 1,091 DIP. Windows constrained some sizes. The probes simulate available space. Enlarged Quickstarts labels use 150% local TextBlock sizes only. |
| Keyboard | In the final preview a Bengali Quickstart opened the New project dialog. Escape returned to the row. Tab placed the visible focus ring on the English row, Enter opened its dialog and Escape dismissed it. The review logged Cancel and Close default for project deletion, audio deletion and recovery. All three retained route, selection and prior focus on dismissal. |
| Interactive recovery | In the second preview Ctrl+K opened Asset library. Locate file opened the Windows picker. Selecting the matching local WAV and choosing Restore copy returned playback controls. A live Enter press with Cancel visibly focused dismissed deletion. The recording remained and reappeared after restart. No destructive UI confirmation was accepted. |
| Bengali editing | A mixed multiline draft survived project creation. An additional Unicode edit with conjuncts, punctuation, Bengali digits and English was saved with Ctrl+S. A cold relaunch and reopen restored the 107-character script and selected take. A mismatched voice disabled generation. Live IME composition and assistive technology are pending. |
| Real models | All five installed files matched catalog SHA-256 values. Tiny Swara F/M and Piper LJ Speech rendered five local examples. The dialogue joins two Bengali voices and the switch uses a separate English utterance. No single-voice language switching, listener score or regional qualification is claimed. |
| WAV and links | PCM matched source audio in all five WAV renders. The final files contained 102959, 103900, 132360, 101284 and 116453 frames in order. Track 05 had one full-scale sample at 2.304 seconds. Audibility is unassessed. Reopening the narration selected the correct export path. Shared deletion was rejected. The full Windows Save As test was in V6. |
| Dependency review | The restored NuGet graph reported no affected packages. Base Python audit still reports Pillow 13.0.0. The maintainer lists 13.1.0, unavailable on the configured index. No suppression or dependency changes. |

Private evidence resides under output/screenshots/native-v7, output/audio/native-v7 and output/reports/native-v7. The latter includes checks.txt, measurements.csv, layout-probes.csv, listening.csv, build and test logs and the PDF hash. The V7 PDF includes native images and clearly separated proposal drawings. All remain local.

# Windows validation · Signature V6

The final native captures use 3793b24 in an isolated x64 WinUI preview. The earlier pass used 7155f86 for interactive template creation and restart. Use the build and isolated test commands in the archived V5 section below. Publish the desktop project with VoiceJibonUITest and VoiceJibonDesignReview true into a new ignored directory. Use only a blank preview-data profile with authorized, catalog-verified Tiny Swara and LJ Speech files. Set VJ_PILOT_REVIEW=1 and VJ_PHASE4B_REVIEW=1 only for this process. The Windows client still uses the existing local engine. The native run creates disposable items and must never target personal storage.

## Measured results

| Check | Result |
|---|---|
| Release x64 | Build succeeded with zero warnings and errors. First-pass WinRT collection warnings were corrected |
| Desktop | 72 passed, zero failed, one live feed skip. Includes draft migration, Unicode, shared media, template language and deletion guards |
| Development | 7 passed |
| Isolated engine | 24 passed, six skipped, two deselected. Starlette test client deprecation warning |
| Native scope | All 15 destinations captured in light. Five additions also captured in dark and short windows. 43 original client and dialog PNGs |
| Resize probes | 150 measurements, zero outer horizontal overflows across the five new views. Actual scale 100%. Window sizes simulated 125%, 150%, 175% and 200% |
| Startup | One populated-pack run reached visible and interactive callbacks at 2.375 and 4.061 s. Health took 1.866 s. Healthy review entry at 6.115 s. Idle sample 208.1 MiB |

For requested 1280 × 720, 1366 × 768, 1600 × 900 and 1920 × 1080 at divisor one, the measured clients were 1264 × 711, 1350 × 759, 1584 × 891 and 1904 × 1071 DIP. Both 2560 × 1440 and 3840 × 2160 were capped at 1924 × 1091. At 624 × 451 the revised history shows the first row and its actions with the player closed. Extent measurements cannot certify every child or mixed DPI behavior.

## Interactive native checks

- Ctrl+K, a Bengali search and Enter opened the saved story. Using Bengali announcement created a separate project with a Bengali name and digits. After restart the announcement survived and the previous story reopened with 1.15x speed, Tiny Swara F and the same selected recording.
- On the final build, the project menu duplicated the story. Both names appeared on the shared audio row. Removal was absent from its menu. Tab and Shift+Tab visibly moved focus between the row menu and the export notification. UI Automation sometimes reported stale focus.
- Asset library export through Windows Save As produced a Bengali filename. The selected source, automated WAV export and picker export matched in decoded PCM, including all 210342 mono frames at 22050 Hz, 16 bits, 9.53932 s. PCM SHA-256 b9cd117ab5e1048cf811966a0a8d5b2018b0ec161eb2d458f48dcfd3dca17453.

## Instrumented client and separate model checks

- The actual local engine acknowledged a Bengali cancellation with no saved take. The next generation succeeded. A second English project exercised switching and restoration of a 250 ms pause, rate and selection. Muted preview advanced to 0.750 s.
- Filter evidence includes a transcription category, Bengali templates, a project favorite, Bengali project and history searches and imported audio. The native dialog checks preserved focus and selection after dismissal.
- Deleting a disposable duplicate through the project store preserved the media. A linked file refused removal. A temporary import was removed from disk, flagged in the library and restored. The unlinked removal dialog was dismissed.
- A separate temporary installer test injected a timeout, verified cleanup and retried the pinned Tiny Swara download over the network. All three files passed the catalog digest check. This did not exercise the native retry button.

Local evidence is under output/screenshots/native-v6, output/audio/native-v6 and output/reports/native-v6. The 28-page owner review is output/pdf/voiceJibon-native-ui-review-v6.pdf. See [open checks](KNOWN_LIMITATIONS.md).

---

## Archived V5 evidence

# Windows validation · Signature V5

Release x64, .NET 10 and WinUI 3. The installed-pack run used 3f9ab62. The empty profile and first interactive History save used 576eeec. Each review used isolated temporary local storage. No personal project, voice recording or external service supplied test content.

## Build and isolated checks

```powershell
dotnet build VoiceJibon.sln -c Release --no-restore
dotnet test tests/VoiceJibon.Tests -c Release --no-build
.venv/Scripts/python.exe -B -m unittest scripts.test_development
.venv/Scripts/python.exe -B -m pytest ai-engine -q --ignore=ai-engine/test_speaker.py -k "not train and not real and not swara_worker"
dotnet list VoiceJibon.sln package --vulnerable --include-transitive
```

Build succeeded with zero warnings and errors. Desktop passed 69 with one live feed skip, including regression coverage of the task journal, time labels and selection. Seven development checks passed. With VJ_MODELS and VJ_ROUNDTRIP unset, isolated engine tests passed 24, skipped six and deselected two. The run emitted a Starlette test client deprecation warning. See [dependency limits](KNOWN_LIMITATIONS.md).

## Interactive Windows checks

- Entered Bengali and English together, performed undo and redo and checked the mixed-script guard. Then entered Bengali only, chose Tiny Swara M, generated locally and observed muted playback to completion. Windows Save As wrote a Unicode WAV filename. Decoded mono 16-bit PCM matched the selected source for all 94,257 frames at 22,050 Hz (4.27469 s). A restart restored the Bengali draft and voice.
- In History a Bengali query returned three results. Tab and Shift+Tab visibly moved focus between Export and Delete. Automation focus metadata occasionally lagged. Windows Save As for Riverbank matched that run's 68,414 frames (3.10268 s). Compare exports with their original source because separate renders can differ.

## Instrumented native runs with real local models

Publish the desktop project in Release to a fresh private directory with VoiceJibonUITest and VoiceJibonDesignReview set to true. Restrict VJ_PILOT_REVIEW=1 and VJ_PHASE4_REVIEW=1 to the isolated process. Use separate empty and populated profiles. The existing Tiny Swara files matched all three catalog hashes. Credit Xeven7 for Tiny Swara (Apache-2.0) and AI4Bharat for Rasa (CC BY 4.0). Piper supplied the English voice. No model download or training was needed.

- Dismissing pack review preserved draft and focus. A voice-library round trip restored 7,209 characters, selection start 13, length 12, scroll offset 230, speed 1.15 and pause 250 ms.
- The engine acknowledged cancellation of live Bengali generation, leaving zero takes. The next Tiny Swara F generation produced 5.88535 s. Muted playback advanced from 1.250 to 1.850 s after seeking. A controlled missing input produced a real failure entry. Dismissing export, delete and pack removal preserved the route, focus and selection.
- A separately rendered Riverbank take decoded to 68,414 frames in all four formats. WAV and FLAC matched PCM exactly. MP3 and OGG normalized dot products against the source were 0.988560 and 0.992415 respectively. These are automated signal checks. Only WAV used the interactive Windows picker.

## Layout and timing

At real scale 100%, the maximized client measured 1920 × 1032 DIP. Short player checks included 734 × 651 and 624 × 451 with Generate and Export accessible. Thirty History probes covered requested 1280 × 720 through 3840 × 2160 at divisors 1, 1.25, 1.5, 1.75 and 2. No horizontal overflow was measured in the outer viewport. Window resizing simulated the larger scale settings. The largest client was capped at 1924 × 1091. These probes cannot certify actual DPI transitions or every child control.

One installed-pack run reached a visible render callback at 2.477 s and an interactive render callback at 3.988 s. Health initialization took 1.865 s. Healthy review entry occurred at 6.034 s. The idle working set sample was 201.9 MiB. Callback timings approximate visibility and readiness.

Local evidence includes output/reports/native-v5 for checks, CSV measurements, PCM comparisons and checksums, output/screenshots/native-v5 for native client and dialog captures and output/pdf/voiceJibon-native-ui-review-v5.pdf for owner review. OS overlays are excluded from those captures.
