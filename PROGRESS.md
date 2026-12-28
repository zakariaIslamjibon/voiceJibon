# Milestone log

## Compare two phrase readings · 29 December 2026

Added Create pair to the native Bengali phrase editor. Both takes remain attached to the original script. The comparison shows the phrase settings and preserves the previously saved pair until explicit replacement. A timing change between passes stops the second reading. Backup validation rejects damaged rules. The Release build passed with zero warnings and errors. The .NET run passed 419 tests and skipped one remote feed check. See [Windows verification](docs/WINDOWS_VALIDATION.md) for the separate installed-model results and [next work](NEXT_TASK.md) for paragraph recovery.

## Packaged phrase check · 29 December 2026

Recorded 32 new synthetic phrase renders and four grouped number checks with the packaged engine. The শপ versus সব discrepancy also appeared with directly entered Bengali on both speakers. Keep pronunciation choices local and compare takes. See [speech measurements](docs/SPEECH_EVALUATION.md).

## Bengali phrase readings and grouped digits · 29 December 2026

Added an optional per-script pronunciation editor to Text to speech. It keeps the original text, supports both original Bengali narrators and leaves full English sentences alone. Added a quiet consonant guard at language transitions and two complete domestic mobile layouts. No new model, shared dictionary or default voice change.

Windows Release built with zero warnings and errors. The .NET suite passed 412 tests with one optional feed check skipped. The final isolated Python run passed 355 with 42 skipped. Separate installed-model checks covered 57 speech and bilingual cases, two long retries and 18 digit sequences. See [Windows verification](docs/WINDOWS_VALIDATION.md) and [speech measurements](docs/SPEECH_EVALUATION.md). The female coffee shop reading needs further checks. This work does not establish naturalness or speaker identity.

## Signature workspace and local handoff · 29 December 2026

Updated shared navigation, current route, search, light and dark controls, home shortcuts and voice discovery in the existing WinUI application. Added the original-voice chooser, project history and two selectable take cards with audio-derived waveforms. The new Music tabs work with local recordings and composition briefs. Transcript tools share the source across editing and dubbing, provide a timed subtitle list, and add HTML, DOCX and conditional Windows PDF export.

Release build succeeded with zero warnings and errors. The Windows test run passed 394 cases with the remote release feed skipped. Twelve development checks, the active inventory check and lint passed. The installed-model run and native interface evidence are recorded separately in [Windows validation](docs/WINDOWS_VALIDATION.md). The 490-row ledger now records partial evidence for music preview, library and export. Generative music, a hosted marketplace, expressive tags and speaker continuity across languages are outside these results.

Continue the held-out mixed phrase comparison from [the handoff](NEXT_TASK.md). Preserve owner data, existing synthetic evidence and the isolated-library boundary.

## Core Voice roadmap and fixed-phrase comparison · 29 December 2026

The [roadmap](docs/IMPLEMENTATION_ROADMAP.md) now separates the usable local edition, outstanding Core Voice checks and release dependencies. Both Windows runs for `0619247` and `25ec127` succeeded. No new capability was counted from the roadmap update.

Measured twelve mixed readings. Six additional controlled pairs shared identical English PCM. Two local example projects restored through the application backup reader in an isolated database. Each kept the original script, two recordings, the comparison pair and project pronunciation rules. Keep the examples private. See [speech evidence](docs/SPEECH_EVALUATION.md) for the next comparison.

## Selected speech emphasis · 29 December 2026

Added local 2, 4 and 6 dB emphasis to full original speech takes in Audio cleanup. Explicit waveform bounds avoid guessing spoken word timing. Each edit keeps the original and saves a separate full-length take. All four native readings passed undo, redo, restart and sample comparisons. [Measurements](docs/WINDOWS_VALIDATION.md) cover both mixed narrators, Bengali and English. Windows tests passed 389 with one optional skip. Continue with bilingual phrase cadence.

## Core Voice for Windows · 29 December 2026

Assembled a local x64 edition with an independent library, five verified starter packs and five synthetic listening samples. Added a second mixed narrator, six editable reading styles and multi-category voice filtering. See [the user guide](docs/Manual.md), [native restart and private export evidence](docs/WINDOWS_VALIDATION.md) and [measured delivery](docs/SPEECH_EVALUATION.md).

The x64 build had zero warnings and errors. Windows tests passed 384 with one skip. Isolated engine tests passed 326 with 42 optional skips. The installed mixed male voice test ran separately. Synthetic private references exercised recovery and withdrawal. Personal identity, naturalness and regional accent quality still need authorized listening evaluation. No binaries or recordings are published. Continue with selected passage emphasis.

## Shared measurement ranges and ছোট্ট · 28 December 2026

Completed bn-quantity-ranges and bn-small-word. Fixed unwanted English unit switches and a lost Bengali stop. Unchanged English controls and stored scripts. [Swara measurements](docs/SPEECH_EVALUATION.md) and [Windows persistence](docs/WINDOWS_VALIDATION.md) cover the two original voices and a restart. Windows passed 377 with one optional skip. Isolated Python passed 322 with 41 optional skips. Separate model tests passed for measurements, ছোট্ট, local SDK rendering, multi-take training recovery and engine jobs. Next measure English phrase gaps inside Bengali sentences.

## Bengali words and quoted prices · 28 December 2026

Completed bdt-quoted-amounts and bengali-loanwords-expanded. Both Bengali voices read the five price forms. Seven common words can now stay with the surrounding Bengali voice when enabled. Original text, project separation and earlier unaffected paragraph keys survive. [Speech checks](docs/SPEECH_EVALUATION.md) and [native export](docs/WINDOWS_VALIDATION.md) cover separate model and Windows runs. Isolated Python passed 313 with 40 optional skips. Windows passed 369 with one optional skip. Next address the English switch in ৩–৫ km.

## Mixed English controls and quote timing · 28 December 2026

Completed mixed-english-control. Fixed sentence and clause handling at closing quotes, protected quiet English edges and eased abrupt converted onsets in both directions. The cached Whisper automatic selection resets correctly. See [measurements](docs/SPEECH_EVALUATION.md) and [native restart and six exports](docs/WINDOWS_VALIDATION.md). Isolated Python passed 308 with 40 optional skips. The separate speech group passed 54 with three skips. Next check quoted BDT amounts with original script offsets.

## Bengali phrase onset after English · 28 December 2026

VJ-08.25. Localized a change to the first two words of a mixed reference fragment beginning with একটু দেরিতে and a following word. [Measured](docs/SPEECH_EVALUATION.md) 10/14 to 14/14 exploratory matches, then 12/12 with both forms in new contexts. No converter or manuscript changes. Passed 293 isolated tests with 38 optional skips and 46 in the local speech group with two skips. Rechecked all six formats on a new private Windows profile. Next isolate English switch accuracy under VJ-08.26.

## Mixed private speech · 28 December 2026

VJ-09.01. Join only after conversion and preserve the approved references, complete source windows and separate sentence and paragraph pauses. [Two synthetic sets](docs/SPEECH_EVALUATION.md) yielded shorter quiet intervals at 28/30 switches with 56/59 selected Bengali tokens retained in both comparisons. [Windows preview](docs/WINDOWS_VALIDATION.md) passed profile creation, cold restart, six private exports, cancel and withdrawal. Isolated Python 292 passed and 38 skipped. Local speech group 45 passed and two skipped. No speaker likeness claim. Investigate the three recurring recognition errors next.

## Mixed Bengali genitives and BDT · 28 December 2026

VJ-08.25 and VJ-08.26. Scoped the YA correction to four genitives. Added Bengali BDT prefix and suffix amounts with Windows language checks and source position tests. Kept one variable acoustic transcript visible in [speech diagnostics](docs/SPEECH_EVALUATION.md). Passed 353 Windows tests with one optional skip, 290 isolated Python checks with 37 optional skips and 10 separate installed-model tests. The [native export](docs/WINDOWS_VALIDATION.md) matched 522,407 frames. Continue with synthetic mixed reference continuity under the existing consent rules.

## Bengali vowel signs at language switches · 28 December 2026

VJ-08.25. Kept Bengali RRA and its following vowel distinguishable inside the local Swara phonemizer. Held-out target transcripts improved from 20/32 to 29/32, with two regressions recorded. The Windows release build was clean. Passed 347 Windows tests with one optional feed skip, 282 isolated Python tests with 36 optional skips, 12 development tests and five separate installed-model tests. The mixed restart export matched all 457,467 frames. See [speech diagnostics](docs/SPEECH_EVALUATION.md) and [Windows evidence](docs/WINDOWS_VALIDATION.md). Next check whether YA needs an independent correction.

## Mixed phone and percentage readings · 28 December 2026

VJ-08.26 now keeps the plus sign and individual digits for two parenthesized international mobile layouts. A spaced percentage retains the Bengali unit. Explicit শতাংশ follows the number across an English label. Passed 281 isolated Python tests with 35 optional skips. Separate installed checks included 14 digit sequences, nine mixed renders, percentages, retry and audio joins. See [speech evidence](docs/SPEECH_EVALUATION.md). Next investigate recognition of the final word after a discount.

## Audiobook restart and master reuse · 28 December 2026

VJ-08.09 now checks a saved book against the title, chapter recordings, order and master audio before reusing it. Only seven chapters remained after an interrupted twelve-chapter production. Locked output, retry, a second restart and deliberate master substitution passed in an isolated native profile. Three exports matched independently. Release build clean, 347 Windows tests passed with one optional feed skip. See [Windows evidence](docs/WINDOWS_VALIDATION.md). Next check international mobile formats at language boundaries.

## Quoted measures in mixed scripts · 28 December 2026

VJ-08.26 now handles five pairs of punctuation around the full quantity in both the editor and speech engine. Five previously failing phrases remained in Bengali. The Windows build had no warnings or errors. Passed 346 Windows tests, 268 isolated Python tests, 12 development checks and three installed-model tests. One optional feed and 35 optional Python cases were skipped in the isolated runs. See [speech](docs/SPEECH_EVALUATION.md) and [native export](docs/WINDOWS_VALIDATION.md) evidence. Continue with longer mixed book recovery.

## Mixed speed and quantity readings · 28 December 2026

VJ-08.26 and VJ-08.25 now preserve Bengali case endings across short units, distinguish a unit from a code label and narrow a Swara phonetic change to the spoken 80 km/h phrase. The held-out speed target improved from 3/8 to 8/8 across the two original Bengali voices. Four mixed targets were retained. See [speech controls](docs/SPEECH_EVALUATION.md) and [Windows checks](docs/WINDOWS_VALIDATION.md). Release build clean, 337 Windows tests passed with one optional skip, 262 isolated Python checks passed with 35 skips. Tested the installed voices and recognition separately. Quoted metric symbols remain open.

## Saved voice preview · 28 December 2026

VJ-08.14 now streams candidate identities without loading skipped manuscripts. Preview and adjacent lookup stop on cancellation. Original voice preview excludes clone and reference rows. The 12,000-row isolated test and native 4,096-row extension preserved the selected take. Three WAVs matched independently. See [Windows evidence](docs/WINDOWS_VALIDATION.md). Release build clean, 333 Windows tests passed and the optional release feed skipped. Next compare held-out Bengali measures in both voices.

## Bengali measurement context · 28 December 2026

Completed bn-full-measure-endings and bn-metric-symbols. The native voice check and local text preparation accept seven explicit metric spellings. Fifteen reading pairs reduced 22 internal switches to five. A 250 mL recognition error prompted a separate 24-recording comparison before extending the long hundred ending to measures. See [measurements](docs/SPEECH_EVALUATION.md) and [Windows exports](docs/WINDOWS_VALIDATION.md).

Release build clean. 332 Windows tests passed with one optional skip, 247 isolated Python tests passed with 35 optional skips, 12 development checks and three installed-model tests passed. Windows CI succeeded on the preceding 48e3764 commit. Next check saved voice audition on a large synthetic library.

## Grouped numbers and project pronunciation · 28 December 2026

Completed bn-grouped-number-context and bn-mixed-form-preference. Mixed scripts pair grouped quantities with explicit Bengali measures. A project can keep Bengali endings and PIN or OTP labels with its original Bengali voice. Ten target digit sequences matched across both Swara voices after the change, up from two. In 43 same-source switches the mean quiet interval fell from 158.4 to 145.8 ms. See [speech measurements](docs/SPEECH_EVALUATION.md) and [exact native exports](docs/WINDOWS_VALIDATION.md). No independent listener score.

Release built without warnings. Windows tests passed 323 with one optional skip after a regression check for incomplete code groups. Isolated Python tests passed 233 with 34 optional skips and development checks passed 12. An empty model path initially enabled three installed-pack tests without packs. All three passed with the configured local packs. Six separate model checks passed in total. Two mixed checks passed again after the final onset refinement. The next step covers full Bengali measure endings.

## Mixed turn recovery, timing and Bengali initials · 27 December 2026

A cancelled turn kept the previous selection. After switching episodes the late take stayed separate in the library. Replacing only the bilingual guest kept both adjacent recordings. Independent Windows exports verified 183,941 original frames, 184,089 revised frames and 195,114 frames after two optional speaker pauses. A restored backup, cold restart, three unpadded turns and timing reset matched the intended samples. See [native checks](docs/WINDOWS_VALIDATION.md).

The Bengali name pass removed 28 false sentence gaps in paired local renders. Automatic recognition still varied on some initials. Six additional readings preserved real breaks. A valid extensible PCM fixture initially failed. The reader now checks its PCM subtype even when the audio library exposes raw extra format bytes. See [measurements](docs/SPEECH_EVALUATION.md).

Release build succeeded without warnings. 310 Windows tests passed and one optional feed check was skipped. 221 isolated Python tests passed with 33 optional skips. Twelve development checks and two separate local model tests passed. Next eligible work covers Bengali numbers at language boundaries.

## Original mixed narration and project pronunciation · 27 December 2026

Completed mixed-language-continuity, bn-project-loanwords, mixed-english-titles and bn-loanword-coverage. Five isolated Windows launches verified missing Piper, saved draft, generation, restore, independent pronunciation opt-in and opt-out and exact exports. The same-source 28-switch comparison reduced mean quiet time from 246.6 to 131.5 ms and mean level difference from 1.38 to 0.53 dB. Nine title pairs kept real pauses and removed six false ones. See [speech evaluation](docs/SPEECH_EVALUATION.md) for the 48 loanword recordings, 30 controls and remaining recognition failures. These checks do not certify a single speaker, accent or naturalness.

Release build clean. Windows tests 299 passed and one release-feed check skipped. Python 206 passed and 32 optional skips. Twelve development checks and four separate installed-model tests passed. See [Windows verification](docs/WINDOWS_VALIDATION.md). Next check mixed dialogue turn regeneration and preservation of adjacent audio.

## Mixed Bengali measurements · 27 December 2026

VJ-08.04 remains partial. Mixed narration now sends a separated value and explicit Bengali measure to the same voice after an English label. In 12 local paired readings, six targeted routes changed and six controls kept their original segmentation. [Measurements](docs/SPEECH_EVALUATION.md) include the recognition limits. The isolated Python suite passed 191 tests with 31 optional skips. Next verify the Windows mixed workflow with an unavailable English pack, recovery and exact exports.

## Voice Library, Bengali titles and counts · 27 December 2026

VJ-08.13 verified for the documented original voices. Voice selection now accounts for pronunciation rules and keeps earlier audio. VJ-08.27 verified for supported titles and units. Four selected WAVs matched across two native scenarios. See [Windows verification](docs/WINDOWS_VALIDATION.md).

Corrected unwanted name breaks and dropped hundreds. [Speech evaluation](docs/SPEECH_EVALUATION.md) records eight name comparisons, 18 numeric comparisons and 12 additional recordings. VJ-08.26 remains partial. Release compiled without warnings or errors. 289 .NET checks passed with one skip, 185 Python checks passed with 31 optional skips, 12 development checks passed and 10 targeted model checks passed separately. Next verify both directions of mixed narration under VJ-08.04.

## Bengali voice selection in Windows · 27 December 2026

Fixed desktop language detection for explicit temperatures. The isolated editor generated two distinct Bengali recordings without an English pack. Relaunch preserved the original script, voice and selected export. [Independent verification](docs/WINDOWS_VALIDATION.md) matched the selected 67,032 frames. Release had zero warnings and errors. 287 .NET checks passed with one external skip. Ruff and the NuGet check passed. No engine changes since the previous isolated and model runs. [Two new model comparisons](docs/SPEECH_EVALUATION.md) found no basis for a global Fahrenheit or morning-word override. The prior GitHub Windows run for c1f262a passed. Next verify the Voice Library handoff across languages and projects.

## Bengali speech quality and batch completion · 27 December 2026

VJ-08.12 verified for original paragraph generation. The Windows preview kept 25 takes after cancellation, resumed the remaining five and rendered all 30 on a separate dictionary change. Both selected exports matched independently. Added overall progress. See [Windows evidence](docs/WINDOWS_VALIDATION.md).

Improved Tiny Swara conversion, dialogue boundaries, timetable readings and temperature pronunciation. [Speech measurements](docs/SPEECH_EVALUATION.md) separate acoustic checks from listener evaluation. Release built with zero warnings and errors. 277 .NET tests passed with one external skip. 169 Python tests passed with 29 optional skips. 12 development checks passed. Ten selected local model tests passed separately, with the temperature case extended and rerun for 100 degrees. Next investigate Fahrenheit and the remaining first-word discrepancy. Bengali speech and normalization remain partial.

## Interrupted batch recovery and Bengali measurement units · 27 December 2026

Restored original paragraph output across a controlled interruption before database commit. The saved ticket, request fingerprint and worker file digest must match. The library updates the selected take, retry progress and pending marker together. Tested restart with earlier damaged audio, an unrelated file and transaction rollback. Added six dotted Bengali measurement forms and verified distance and weight examples separately with local synthesis and recognition.

Windows Release built without warnings or errors. The isolated runs passed 276 .NET tests with one external check skipped, 134 Python tests with 26 optional skips, 12 development checks and Ruff. [Native recovery](docs/WINDOWS_VALIDATION.md) and [speech results](docs/SPEECH_EVALUATION.md) record the scope. Both workflows remain partial. Next run the longer mixed batch case in TASKS.json.

## Long readings and speed recovery · 27 December 2026

Added up to 100 named positions per saved original reading. A jump uses the exact audio frame and preserves the selected export. Older and newer take searches and voice auditions can cancel superseded work. Identity checks read PCM blocks without building redundant waveforms. Original speech speed settings survive a Windows decimal separator change.

The isolated interactive Windows preview reopened a 4,679-character script with its engine running and the intended recording selected. [Native checks](docs/WINDOWS_VALIDATION.md) covered compact restart, corrupt and missing audio, late cancellation and paragraph recovery. [Model results](docs/SPEECH_EVALUATION.md) include three speed pairs and full export comparisons. The release solution built without warnings or errors. 260 .NET checks passed and one network check was skipped. 124 Python checks passed with 25 optional skips. Twelve development checks and Ruff passed. The local model cancellation run was separate.

[Voice and Music](docs/VOICE_MUSIC.md) now records 45 verified cases, 179 partial, 72 not started, 3 blocked and 8 research entries. Historical coverage remains at 490 entries. Next, test a worker interruption before the paragraph database commit. Full books, physical output checks, regional authenticity and listening quality remain open.

## Core speech, local rights and training time · 27 December 2026

Signature is frozen. The [active ledger](docs/VOICE_MUSIC.md) selects 293 retained workflows and 14 additional checks. It records 44 locally verified, 180 partially implemented, 72 not started, 3 blocked and 8 requiring research. The historical inventory remains available separately.

The first unnamed render now owns a persistent project. Earlier takes, saved comparisons, permissions and exact selected audio survived relaunch in isolated Windows profiles. Recovery skips bad candidates. Journaled history removal restores a staged take if the row survived. Bengali prices retain the spoken hundreds. The training report now uses completed epochs. See [Windows checks](docs/WINDOWS_VALIDATION.md), [price and export measurements](docs/SPEECH_EVALUATION.md) and [CPU timing](docs/Training.md).

A separate interactive build opened with ten navigation destinations and the local engine running. Release built without warnings. The local runs passed 247 .NET, 124 offline Python and 12 development checks. One network check and 24 optional model or hardware checks were skipped in those suites. Five real price and two synthetic CPU training cases passed separately. A previous interrupted batch left incomplete files and was excluded. No personal data, new weights, production packages or screenshots are included.

Next, run the long mixed narration recovery case in [the task queue](TASKS.json). Real speech quality, regional authenticity, physical assistive devices, GPU timing and offline music generation need additional work.

## Voice and Music on Windows · 26 December 2026

Owner visual review is pending. [Signature evidence](docs/design/SIGNATURE_WINDOWS.md) tracks ten destinations separately from the historical backend ledger. Matched the baseline speech editor and timeline at 1366 × 768. Captured 100 client views in two themes, five sizes and ten workspaces. The local index links 142 native images. The interactive build launched with its own library, reported a running local engine and exposed all ten destinations to Windows UI Automation. The smoke check navigated from Home through speech, Music, Settings and back.

Release x64 built with zero warnings or errors. 236 .NET checks passed, one external release-feed test skipped. The isolated engine passed 108 checks with 17 skips. Eleven development checks and Ruff passed. Local model checks were separate. Two bilingual takes, older-take WAV selection, restart, conversion, mix export and permission withdrawal passed using synthetic data. No training or music generation ran. Physical accessibility checks and listener judgments remain open. Stop here for the owner's visual decision. VJ-10.27 remains deferred.

## Numeric training report · 25 December 2026

VJ-10.28 now exports the active checkpoint metrics to CSV. A native run trained one epoch on 9.30 seconds of local synthetic Bengali speech. The seven numeric values matched the saved report without rounding. Validation loss was 0.19417109340429306 and two held-out windows had signal. This was a direct export to an isolated test path. Interactive save-picker behavior and raw event logs remain open. Release built without warnings, 234 .NET checks passed and the optional external release-feed test was skipped. Next, measure and improve the training time estimate.

## Protected profiles, regional inventory and training recovery · 25 December 2026

[28d5f0c passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51757750002). A cold start of the isolated non-automated preview restored the selected Bengali take, unchanged text and independent 250 and 550 ms settings. Search, favorite filtering, tags and profile editing passed their local scopes in My voices and Voice library. Synthetic OpenVoice preview bytes survived metadata edits. Withdrawal disabled both profiles and blocked preview access. One synthetic clip matched the Sylhet district inventory and none matched after withdrawal. Location labels confer no accent verification.

Release built without warnings. The .NET suite passed 233 tests with one live-feed skip. Isolated Python passed 108 with 17 opt-in skips. Two separate CPU workflows exercised single-reference and multi-take fine-tuning. An extended single-reference run confirmed recovery refusal after a one-sample change and subsequent inference with the original restored. See [Training](docs/Training.md). No personal training or model distribution. The ledger contains 45 verified local scopes, 213 partial, 210 unstarted and 22 research entries. Next, implement local export of the current training report under VJ-10.28.

## Pause and speaker workflows, Bengali recognition and resumption · 25 December 2026

Starting from 38a0cf8, VJ-08.28 and VJ-13.06 passed their local scopes. VJ-12.23 now supports optional individual Bengali words. See [synthetic measurements](docs/SPEECH_EVALUATION.md) for the 12 native exports, the 11 to 3 word-edit change on 100 synthetic MMS words and the three-line dub. The ledger preserves all 490 entries. The release build had zero errors and warnings. Local .NET passed 231 with one optional skip. Isolated engine tests passed 107 with 17 optional skips. A separate opt-in run passed 17 model and related checks. The development client warning is now a regression failure.

The local desktop chat uses the [bounded single-writer protocol](docs/DevelopmentRunner.md). Ten offline runner tests passed, including a second writer, lost process, multilingual state recovery, sticky manual stop and expiry. The next eligible work is protected profile search, tags and favorites. No personal recordings were used.

## Bengali digits in local speech · 24 December 2026

[4523cd9 passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51602417135). VJ-08.26 now handles grouped mobile numbers and explicit Bengali code labels. Windows draft recovery, selected audio and independent recognition passed for the eleven-digit example. Isolated Python passed 83 tests with 15 optional skips. The separate model run passed 12 tests. Two MMS round-trip label errors keep the broader requirement partial. See [measurements](docs/SPEECH_EVALUATION.md). VJ-08.27 now handles joined metric units and closing punctuation. The final combined run passed 84 isolated tests with 15 optional skips and 12 separate model tests. Next, measure sentence and paragraph pauses under VJ-08.28.

## Project-specific pronunciation · 24 December 2026

[e1bc0bd passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51601306379). VJ-08.22 and VJ-08.23 passed for literal text rules with a local Bengali narrator. Release passed 228 tests and skipped the optional live release feed. Native reviews passed eight project checks and 55 speech checks. See [measurements](docs/SPEECH_EVALUATION.md). Next, test Bengali telephone numbers and identifiers under VJ-08.26, including leading zeros and neighboring currency and date cases.

## Identical audio and saved master protection · 24 December 2026

[a3bede8 passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51600307201). VJ-25.21 passed for exact mono copies. Added missing saved-master usage checks for VJ-25.23. Release passed 226 tests and skipped the optional live feed. See [measurements](docs/SPEECH_EVALUATION.md). Next, test project-scoped pronunciation rules under VJ-08.22 without changing existing dictionary behavior.

## Book and episode backups · 24 December 2026

[71f0c98 passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51599422014). VJ-25.23 passed for restored scripts, books and episodes. Windows pickers saved and restored both productions. Separate application launches reopened the new masters. Release passed 224 tests with the optional live feed skipped. See [results](docs/SPEECH_EVALUATION.md). Next, check for duplicate audio in Asset library under VJ-25.21.

## Independent script backups · 24 December 2026

[c0a3c24 passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51597407263). VJ-25.18 and VJ-25.19 passed in the single-script scope. Both Windows pickers, a new process and an independent parser verified the round trip. Release passed 220 tests with the live feed skipped. See [measurements](docs/SPEECH_EVALUATION.md). Next, extend transfer to books and episodes with order checks under VJ-25.23.

## Original-voice retakes in a full recording · 24 December 2026

[caefd74 passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51595523723). VJ-08.31 now includes timed insertion, unchanged source recordings, optional blended edges and a project-linked version. Release passed 215 tests with one skip. Four local native runs passed 52 checks. Two new processes confirmed selected revision recovery. See [measurements](docs/SPEECH_EVALUATION.md). Next, handle backup and restoration of an individual local script project without relying on raw SQLite file copies.

## Cropping selected audio · 24 December 2026

[39ddf42 passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51594005870). VJ-19.18 passed in the local mono scope. The Release build had zero warnings and errors. 208 tests passed with one live-feed skip, and the native word and crop run passed 15 checks. The updated preview reopened Script dialogue and First book. See [results](docs/SPEECH_EVALUATION.md). Next, use an original-voice retake in an explicitly selected audio range under VJ-08.31.

## Word positions in Bengali speech · 24 December 2026

[36a3601 passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51592790795). VJ-12.07 passed for local Bengali transcription. The wordNative01 review passed nine checks. Release passed 206 tests with the live release feed skipped. Isolated Python passed 82 with 14 optional skips. All eight checks in the separately enabled Bengali suite passed. See [measurements](docs/SPEECH_EVALUATION.md). Next, crop a source selection to a new version under VJ-19.18.

## Six player formats · 24 December 2026

[0a65b92 passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51591874089). VJ-08.41 passed Windows Save As with the saved episode, selected Bengali speech and a revised bilingual dub. No change to the previous four format choices. Release passed 204 .NET tests with one live feed skip. Native runs passed 55 speech and 24 dubbing and reading checks. See [results](docs/SPEECH_EVALUATION.md). Next, check the local Bengali recognizer's token evidence and expose only reliable word locations under VJ-12.07.

## Comparison persistence · 24 December 2026

[39f452c passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51554769980). Recovered the successful Release build, 199 .NET passes and one skipped live-feed test from compare-final logs. No pending batch manifest was present. The existing book, episode and direct reading suites recorded 10, 16 and 24 successful checks. The 6 savedPair02 assertions, independent WAV comparison and fresh process confirmation cover VJ-08.34. The final launch evidence is in the ignored pair-relaunch.log. See [measurements](docs/SPEECH_EVALUATION.md). Next, add lossless AIFF and Apple Lossless exports under VJ-08.41.

## Direct workspace readings · 24 December 2026

[3088e0d passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51553737570). Added direct original-voice readings and supported pitch transfer for VJ-28.06. VJ-09.05 still needs a genuine voice design model. The final Windows preview saved a new reading, restored pitch and selected both complete productions. Release passed 197 tests with only the live release feed skipped. All 24 spoken checks passed, followed by independent decoding. See [results](docs/SPEECH_EVALUATION.md). Local diagnostic folders readouts2 and desktop-latest are under the ignored .local/retry-pass directory. The developer preview and synthetic evidence are under output/retry-review. Next, validate retained take pairs in VJ-08.34.

## Original Bengali pitch · 24 December 2026

[96197cf passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51552309449). VJ-08.16 now has a bounded original Swara control, per-project storage and pitch-aware batch recovery. Natural-pitch batch identifiers are unchanged. The generated local API schema is current. Six native pitch checks passed and the second process reopened the draft and both productions. Release passed 196 .NET tests with one live feed skip. Isolated Python passed 81 with 14 optional skips and the existing Starlette test client warning. All 14 selected Bengali, Swara and bilingual checks passed separately. See [speech measurements](docs/SPEECH_EVALUATION.md). Next, add a direct adjusted reading to Voice remixing.

## Numbered chapters and turns · 24 December 2026

[13b1a85 passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51550483395). VJ-20.20 passed native folder selection, order and exact audio checks. Section playback and locking now reject changed speech. VJ-20.11, VJ-20.15 and VJ-20.18 have additional evidence. [Results](docs/SPEECH_EVALUATION.md) include 26 native assertions and independent sample comparisons. Release built without warnings. 195 .NET tests passed and the network release check was skipped. The next local task is swara-pitch-control.

## Saved book and episode selection · 24 December 2026

[d264160 passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51549211894). No distinct pending 14-command manifest was available. Recovered the completed build and native check logs before extending the tests. VJ-20.21 and VJ-20.22 passed fresh-process selection and independent sample comparisons through Windows Save As. The saved mix reuses the cancellable player scan and rejects replacement before changing the player. VJ-20.14 now measures signal issues. Release built without warnings. 188 .NET tests passed, with only the live release feed skipped. Seven book and twelve episode checks passed in separate local test libraries. See [speech measurements](docs/SPEECH_EVALUATION.md). Next, implement production-chapter-export.

## Paragraph and production integrity · 24 December 2026

[eabd05a passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51546770799). VJ-08.12 now commits the sample digest and checks interrupted batches. VJ-08.10 and VJ-08.32 protect locked chapters and retakes. See the [measured local results](docs/SPEECH_EVALUATION.md). The native suites passed 21 paragraph, 11 episode and 22 dubbing and reading assertions. All three episode exports matched the expected samples. A later interrupted book and episode check committed section links before preview, verified 277,437 frames in both chapter orders and independently verified all 186,737 samples in each final episode variant. VJ-20.06 and VJ-20.15 have local evidence. Release passed 187 .NET tests with only the live release feed skipped. The local ledger preserves all 490 IDs. Continue from production-master-reopen in TASKS.json. Keep personal material and generated output out of the repository.

## Cue comparison · 24 December 2026

[d815377 passed Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51544258882). VJ-13.14 in the working tree adds native cue audition on matching versions of the original and dub. Both stopped at frame 41,895. The isolated test suite also checked 16-bit and float-width frames including stereo, range bounds and releasing the limiter. The native comparison suite passed 22 assertions and the new dub export passed independent decoding. VJ-11.05 passed native cleanup, independent exported pair reconstruction and isolated rollback checks. VJ-08.37–40 passed real Windows Save As and decoded comparisons. The ledger now verifies these four export scopes plus VJ-13.14 and VJ-13.17 within the documented local limits. The 490 IDs are unchanged. Release passed 184 tests with one live feed skipped. See [measurements](docs/SPEECH_EVALUATION.md). Next, check the integrity of saved partial paragraph files under VJ-08.12.

## Passage restart and audio integrity · 24 December 2026

Recovery point from 73497f5. The baseline reopened the draft without the failed passage. In a fresh isolated Windows preview, relaunch exposed Retry passage. A native click saved only the selected 57,624 frames of Bengali speech at 22,050 Hz. The next restart had no stale retry. The named-project repeat also passed, with a second document containing identical text. The first mixed dub kept 202,450 frames. The initial model folder lacked MMS. All four affected tests and the full engine check passed using the authorized local qualification packs. Seven separate Bengali and Swara checks passed, including two correctly separated river phrases. VJ-13.17 retained a retake and invalidated only a substituted file. VJ-08.37–40 and VJ-13.22 now check all four staged exports. VJ-10.29/36 protects prior weights on failed replacement. VJ-12.02 and VJ-28.06 have synthetic local inference evidence. [Speech results](docs/SPEECH_EVALUATION.md) include timing and waveform measurements. Release passed 172 .NET tests with the live feed skipped. Isolated Python passed 80 with 13 skips. Four separate native runs passed 92 assertions. No new dependency or model license. Next, compare the original and latest dubbed cue at identical playback boundaries in VJ-13.14. Private captures and logs are under the ignored .local/retry-pass folder.

## Original-voice batch transaction · 24 December 2026

Main 9985568 passed [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51513495037). VJ-08.12 now commits paragraph metadata before playback. [Verification](docs/SPEECH_EVALUATION.md) covers two SQLite rollback cases, interruption before playback and an exact retry. Release passed 153 .NET tests with one live-feed skip. The native suites passed 76 assertions. Continue from the first eligible entry in TASKS.json, currently passage recovery after relaunch in VJ-08.31. The worker file handoff is still separate from the database transaction.

## Long bilingual retry · 24 December 2026

Main ab4b06c passed [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51513018106). VJ-08.09 has a separate opt-in [late failure and retry test](docs/SPEECH_EVALUATION.md). The 431.694-second recording passed a complete decode after a simulated late write error. Isolated Python passed 59 with 11 skips, one deselection and the existing Starlette warning. Release remains at 151 .NET passes and one live-feed skip. The next data integrity check is the paragraph checkpoint transaction in VJ-08.12. Follow TASKS.json and preserve the isolated evidence.

## Previous and next recording recovery · 24 December 2026

Main 3b281b9 passed [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51512359606). VJ-08.33 gained [two-way navigation checks](docs/SPEECH_EVALUATION.md), a missing-only endpoint and an exact export. Release passed 151 .NET tests with the live feed skipped. The paragraph and player suite passed 17 native assertions. Continue with late failure recovery for long narration in VJ-08.09. The active task order remains in TASKS.json.

## Playback continuity · 24 December 2026

Main 6af750d passed [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51511715950). VJ-08.36 preserves the existing recording while opening another, cancels outdated scans and protects export after a decoder failure. Release passed 150 .NET tests with one live-feed skip. Three [native suites](docs/SPEECH_EVALUATION.md) passed 70 assertions with the two existing speech packs. The workflow ledger retains 18 locally verified scopes, 231 partial, 219 unstarted and 22 research items. Continue with VJ-08.33 adjacent-take navigation. Wider media coverage and physical accessibility remain open.

## Voice preview recovery · 24 December 2026

Main cc4c123 passed [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51511220847). VJ-08.14 now looks for the latest available original recording of the requested voice. [Windows checks](docs/SPEECH_EVALUATION.md) include the earlier reading notice and a missing-only voice. Release passed 150 .NET tests with the live feed skipped. Next check invalid audio in VJ-08.36. Physical monitoring remains open.

## Paragraph recovery · 24 December 2026

Main b6227d3 passed [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51510254443). VJ-08.12 now reuses completed original-voice paragraphs after cancellation. The [evidence](docs/SPEECH_EVALUATION.md) includes full process relaunch, a missing file and a changed speed. Release passed 149 .NET tests and skipped the online feed. Continue with missing sample handling in VJ-08.14. Large jobs and interruption during checkpoint writes remain open.

## Scripted mixed dialogue · 24 December 2026

Main 03ad946 passed [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51509490842). VJ-08.10 and VJ-08.32 gained [native dialogue checks](docs/SPEECH_EVALUATION.md) with two exact assembled WAVs. Release passed 145 .NET tests with the live-feed skip. Mixed narration uses two voices. Continue with interrupted paragraph batch recovery in VJ-08.12.

## Four speech formats · 24 December 2026

Main 453377b passed [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51507952527). VJ-08.37 to VJ-08.40 gained [decoded output evidence](docs/SPEECH_EVALUATION.md) and staged WAV protection. Release passed 143 .NET tests with one live-feed skip, plus 48 native assertions. The picker and physical listening remain open. Next check mixed-language dialogue and speaker assignment in VJ-08.10.

## Selected passage retry · 24 December 2026

Main 7c31520 passed [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51507310276). VJ-08.31 now offers a draft-scoped retry after a selection fails. The [native run](docs/SPEECH_EVALUATION.md) passed 44 assertions, including real synthesis following a simulated rejection. Release passed 142 .NET tests with the live feed skipped. Continue by checking selected output across the four export formats. Passage splicing remains outside this result.

## Take comparison and recovery · 24 December 2026

Windows CI passed for [b360e80](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51506210577) and [fccca34](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51506334526). VJ-08.34 now preserves a working selection when another file is missing. A [two-voice run](docs/SPEECH_EVALUATION.md) passed 36 native assertions and four sample comparisons. Release passed 142 .NET tests and skipped the live feed. Continue with selected passage retry in VJ-08.31. Physical listening and accessibility checks remain open.

## CPU dependency evidence · 24 December 2026

Added [two supplemental Torch checks](docs/Audit.md) after b360e80. The exact installed CPU version matched the pin. OSV returned a versioned result for the CPU package and PyPI returned one for the public build. Neither lookup reported an advisory. Existing full audits, bootstrap pins, CI configuration, notices and Dependabot policy are unchanged. This is maintenance outside the workflow count. VJ-08.34 remains next.

## Sentence pause placement · 24 December 2026

Main 33df4e0 passed [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51505427273). VJ-08.28 now adds silence only between sentences. The [measurements](docs/SPEECH_EVALUATION.md) include five native takes, three sample-exact exports and an independently decoded long render. The isolated suite passed 59, skipped 10 and deselected one case. Three model-based checks ran separately. Continue with VJ-08.34 and retain the earlier private evidence.

## Bengali spoken values · 24 December 2026

Main ff03c19 passed [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51504730408). VJ-08.25, VJ-08.26 and VJ-08.27 have additional [evidence](docs/SPEECH_EVALUATION.md). Release passed 142 .NET tests with one skip. Isolated Python passed 52, skipped 10 and deselected one real-model test with the existing deprecation warning. A separate local bilingual render and five native takes passed. No full quality certification. Continue with VJ-08.28. The historical design review remains untouched.

## Speech history and rule entry · 24 December 2026

Main 33fce37 passed [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/51504151071). VJ-08.33 and VJ-08.22 now have scoped [native evidence](docs/SPEECH_EVALUATION.md). The checks cover the multiline parser, rule preview, draft, history selection and WAV output. Release passed 142 .NET tests with one live-feed skip. Continue with VJ-08.25. Contextual pronunciation and history deletion remain open.

## Local bilingual speech · 24 December 2026

Starting at main b1dc19e, the owner authorized functional batches independently of visual approval. VJ-08.07 now uses an ordinary two-pack path in WinUI and the Python worker. The [evidence](docs/SPEECH_EVALUATION.md) covers mixed script splitting, full-scale prevention, cancellation, retry, history and selected WAV. Release build passed with 139 .NET tests and one live-feed skip. Python passed 35 isolated tests with ten skips, one deselection and the known client warning. The separate opt-in long render passed. Next address VJ-08.33 history labels and multiline dictionary input. No personal library migration or model training.

## Signature corrections · 24 December 2026

Source f6e55e7 builds on main at 66ccf8a. The [20 corrections](docs/design/WINDOWS_POLISH.md) include immediate editor persistence, playback handoff, accessible search and responsive speech controls. Nine review suites produced 267 captures, including the five new stress cases. The previous baseline is preserved. Await owner visual approval.

## Native Signature owner review · 23 December 2026

Preserved the interrupted audio recipe in b3e6621. Integrated shell, voice, editorial, creative, discovery, collection and supporting surfaces in 96ed22f. Built both the standard app and the isolated interactive preview. The native tests caught and corrected immediate-navigation text loss, a one-frame split error and narrow heading layout. The [review](docs/design/SIGNATURE_WINDOWS.md) covers 45 primary and 45 supporting entries, 262 local images and [checks](docs/WINDOWS_VALIDATION.md). Owner visual approval is the next action. No new inference backend or training.

## Selectable bilingual video captions

a3a9984 added the native video workspace. Selected original and English subtitle streams round-tripped through MP4 and MKV while preserving picture frames and duration. Release passed, 132 desktop tests passed and one skipped. Current scope is 34 of 45 primary and 39 of 45 supporting views, with 17 scoped verifications in 490 workflows. See [Windows evidence](docs/WINDOWS_VALIDATION.md) and [current work](NEXT_TASK.md).

## Video Studio

Following recovery at f8917db, native local video export now copies one picture stream and replaces its soundtrack. Fixed early audio termination. Both tested containers retained 130 frames and matched the 5.2 s duration. [Windows evidence](docs/WINDOWS_VALIDATION.md) · [guide](docs/MEDIA_WORKFLOWS.md). Desktop 131 passed, one skipped. 34 primary destinations and 39 supporting views are native. Of 490 workflows, 17 are verified in scope, 214 partial, 237 unstarted and 22 under research.

## Previous mix recovery

After e2ec5b9, added one prior track list per mix with a recover-as-copy dialog. Desktop 129 passed, one skipped. [Windows checks](docs/WINDOWS_VALIDATION.md) include identical rendered audio. 17 workflows verified within scope, 210 partial, 241 unstarted and 22 under research. The earlier sections are historical.

## Media type selection

50f03f1 added mix caption transfer. Added track filtering for tagged music, effects and ordinary audio. Verified the two-track render against both source signals. Desktop 128 passed, one skipped. [Windows evidence](docs/WINDOWS_VALIDATION.md).

## Transferred mix captions

d332203 synchronized Developer API and Integrations. Optional original and English captions now follow audible mix ranges into Subtitle editor. Release passed with 128 desktop tests and one skipped. See [evidence](docs/WINDOWS_VALIDATION.md). The ledger includes 17 scoped verifications, 207 partial, 244 unstarted and 22 under research.

## Developer tools and Bengali integration

a87dcbb completed independent fade and volume checks. The native API and Integrations views now connect to the live worker contract and an isolated Python speech file. Desktop 126 passed, one skipped. Engine 28 isolated and two separate client model cases passed. Updated the checked-in schema and added a drift test. See [evidence](docs/WINDOWS_VALIDATION.md). The 490 workflows include 17 scoped verifications, 206 partial, 245 unstarted and 22 under research. 33 primary and 39 supporting views are native.

## Timeline verification and volume automation

Desktop 123 passed, one skipped. Independent linear fades passed sample-level checks and native control edits. Source-relative volume automation survived split and join. See [measurements](docs/WINDOWS_VALIDATION.md). The ledger now counts 16 scoped verifications, 207 partial, 245 unstarted and 22 under research.

## Local effects

After timeline work at 0f27c2b, added deterministic sound creation and a searchable effects library. Release passed, 118 desktop tests passed and one skipped. Two selected exports matched source PCM. See [media tools](docs/MEDIA_WORKFLOWS.md). [Coverage](docs/FEATURE_PARITY_MATRIX.md) includes 490 workflows with 14 verified in scope, 208 partial, 246 unstarted and 22 under research. Native views now include 31 primary and 39 supporting entries.

## Sample-aligned timeline

Native split, join, separate fade durations, undo and redo passed the synthetic Windows checks. The four renders matched byte for byte. Release passed, 111 desktop tests passed and one skipped. See [Windows evidence](docs/WINDOWS_VALIDATION.md).

## Native media tools after V9 approval

ac44c09 added independent tracks, batch speech recognition, timed captions and voice production. eed27d8 added named mixes, audiobooks and scripted episodes. 26f8136 connected local management, usage, settings and version details. 3379732 added training consent, checkpoint comparisons and source retention. Release passed. Desktop 106 passed and one skipped, isolated engine 26 passed, separate speaker suite five passed, development seven passed. [Execution and limits](docs/WINDOWS_VALIDATION.md) · [guide](docs/MEDIA_WORKFLOWS.md) · [next action](NEXT_TASK.md). Prior reviews below are historical.

## Phase 4C.2 · V9 owner review

V8 approved at 262521c. 44c7c01 added protected reference profiles and the private local worker. c13d34c integrated the guided native flow, V8 refinements, voice selection and post-restart export. Release clean, desktop 94 passed and one skipped, engine 26 passed with six skipped and two deselected, development seven passed. Seven CPU cases and one DirectML case used synthetic speech. See [Windows evidence](docs/WINDOWS_VALIDATION.md), [recovery](SESSION_RESUME.md) and [owner review](docs/NEXT_STEPS.md). No human likeness assessment. Stop before any new phase.

## Phase 4C.1 · V8 owner review

The owner approved V7. The authorized native expansion was ID 13 only. 1be4928 added private SQLite revisions, audio and permission tests. 32efc46 connected the five-step workspace, search, recording management, rights history, recovery and the two editor changes. The [Windows record](docs/WINDOWS_VALIDATION.md) distinguishes isolated tests from native interactions. Release built clean. Desktop 90 passed and one skipped. Engine 24 passed, six skipped and two deselected. Development seven passed. No model run.

The local 18-page review uses actual WinUI images. Nine [workflow entries](docs/FEATURE_PARITY_MATRIX.md) have new evidence with no unsupported promotion. See [recovery](SESSION_RESUME.md), [open issues](BLOCKERS.md) and [owner checkpoint](docs/NEXT_STEPS.md). No Phase 4C.2 implementation or release.

## Phase 4B · V7 owner review

3d5bf49 and 7b56a62 refine navigation, projects, verified backup recovery, safe confirmation and the shortest native layout. [Evidence](docs/WINDOWS_VALIDATION.md) includes 51 captures, 360 sizing probes, a restart check and five local listening files. Release built cleanly. The 489-entry ledger retains seven scoped verifications. [Phase 4C](docs/PHASE_4C_DESIGN.md) remains design only.

## Phase 4B · V6 owner review

V5 approved. 7155f86 and 3793b24 deliver All tools, Quickstarts, Projects, Asset library and Templates. The [V6 review](docs/PHASE_4B_PROGRESS.md) records 15 native destinations, a real selected WAV and the [next decision](docs/NEXT_STEPS.md). The ledger preserves 489 entries with 7 scoped verifications, 185 partial, 275 not started and 22 under research.

## Phase 4A · V5 owner review

V4 approved. Commits 576eeec and 3f9ab62 refine five workspaces and add five. [Windows validation](docs/WINDOWS_VALIDATION.md) covers live Bengali synthesis, cancellation and two selected WAV saves. The 26-page local review uses 41 available V5 originals and selected V4 comparisons. See [recovery](SESSION_RESUME.md) and [remaining limits](docs/KNOWN_LIMITATIONS.md).

## Phase 3.5 · V4 review archive

Signature V4 retains the five native destinations. The local 81-page review includes 49 application captures and eight labeled design examples. The workflow ledger still records 489 requirements and seven scoped verifications. See [validation](docs/VALIDATION_REPORT.md) and [recovery](SESSION_RESUME.md). Pause here for the owner.

## V3 recovery verification

Retained the original report and verified its hashes. Confirmed application restart, draft recovery, three saved takes, navigation shortcuts and sample identity in the disposable Windows profile. See [verification](docs/VALIDATION_REPORT.md) and [session recovery](SESSION_RESUME.md). The review boundary remains in place.

## Native pilot · owner review

Final application checkpoint a4fe7b0. See [validation](docs/VALIDATION_REPORT.md), [the 90-view matrix](docs/FEATURE_MATRIX.md) and [owner decision](docs/NEXT_STEPS.md). The 55-page local native review uses 38 application captures. The workflow ledger still has seven scoped verifications. No release or merge.

## Signature native pilot · recovery checkpoint

Direction D approved for the five native workspaces and shell only. Work continues on codex/signature-native-pilot from 44d4108. The fourth isolated preview completed 33 captures including readable compare, history and export dialogs. Script, caret, selection and scroll survived a library visit. The short render and its exported WAV both measured 1.84 s. Five dialog dismissals preserved route, focus and take. Desktop tests passed 56 with one skip. Isolated engine tests passed 24 with six skips and two filtered, excluding speaker training. Seven development tests passed. Keep the native review, display limits and owner approval separate from product readiness.

## Round 02 · Signature

The owner declined the previous three directions. Delivered a local [Signature proposal](docs/design/SIGNATURE_REVIEW.md) with 90 PNGs and a linked 96-page PDF. See [QA](docs/design/VISUAL_QA_REPORT.md) for measured limits. No application implementation or release. Await direction approval.

## 2026-12-21 · Direction review pending

The native visual baseline was rejected. Completed a [design audit](docs/design/UI_AUDIT.md), public interaction research and 17 original visual proposals across three directions. [Review the concepts](docs/design/DESIGN_DIRECTIONS.md) before authorizing implementation. Revised eight design entries without changing any functional acceptance or verification date. Native after captures and owner approval remain outstanding.

## 2026-12-21 · Native design review

Added a grouped rail, task search, 17 quickstarts, session-only briefs, regional study planning, typed flow planning and caption review. The [design report](docs/design/DESIGN_QA_REPORT.md) records 78 viewport captures across 26 routes, the Ctrl+Enter fix, real local speech and a bilingual saved cue. Review remains open. [Continue design QA](docs/NEXT_TASK.md) before any new functional work.

## 2026-12-21 · Checkpoint reports

[Studio Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/50714139602) passed. Reproduced the lost training report, then verified recovery across two swaps and a restart in an isolated WinUI profile. Epoch 2 showed two entries and epoch 3 showed three. See [desktop evidence](docs/UX_AUDIT.md). All 22 desktop tests passed with the live feed enabled. Four isolated speaker tests passed. The two real training tests passed in 90.33 seconds with the local qualification packs after an initial run pointed to an incomplete model folder. The test client still warns about its HTTP dependency. No personal data or model artifacts were published.

## 2026-12-21 · Studio signal inspection

[Training diagnostics CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/50713498393) passed. The model-enabled CPU suite passed 35 tests with one hardware skip. The separate GPU run passed eight tests. Studio now links the longest quiet passage and first near-full sample to the playhead. The waveform retains 168 bins. Nineteen offline .NET tests passed with the live release feed disabled. See [the interactive check](docs/UX_AUDIT.md). Sample peaks do not measure intersample peaks or prove distortion.

## 2026-12-21 · Held-out audio

[Long narration CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/50712643779) passed. Added decoded validation signal checks and persistent per-epoch summaries for multi-take training. The isolated WinUI preview completed three CPU epochs and restored the summaries after restart. A separate CUDA job trained, resumed and rendered a new utterance. See [training evidence](docs/Training.md) and [UI review](docs/UX_AUDIT.md). No changes to the personal library, checkpoint format or previously released installers.

## 2026-12-21 · Long narration

The [0.2.1 source release](https://github.com/zakariaIslamjibon/voiceJibon/releases/tag/v0.2.1-preview.1) passed Windows CI. Four downloads matched, the local ZIP passed 7,952 CRC checks and the unsigned MSI contained 7,952 file entries. No installation of that build was tested.

Replaced whole-script splitting with incremental original-text spans. Progress no longer advances by the expanded number of characters in spoken numerals. Sixteen focused tests passed including real cancellation, subsequent generation, and numeral recognition. See [measurements](docs/SPEECH_EVALUATION.md). The old detached runner worktree had no changes to integrate.

## 2026-12-20 · Two Bengali voices and speed

[Windows CI for normalization](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/50638290157) passed. Selected a separate 9 MB Tiny Swara CPU pack after checking its published graph contract and testing the existing phonemizer. Both voices ran through the local job API at three speeds. The full local Python run passed 31 tests in 126.32 s, one hardware test skipped, one test-client deprecation warning. The run included CPU training, checkpoint resume and real recognition. See [speech measurements](docs/SPEECH_EVALUATION.md).

Renaming a WinUI host during testing caused a XAML startup failure. The isolated test build now publishes its own assembly and resources. In that WinUI profile the male narrator rendered a Bengali sentence containing a number, displayed a waveform and saved playable-format audio. The desktop output was independently transcribed. Book and dubbing selections are wired but still need end-to-end tests. The installed 0.2.0 build predates this feature.

## 2026-12-20 · Runner integration and Bengali speech

The runner verified and pushed 480eea4. [Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/50637590205) passed. The live detached task selected bn-numbers but could not run a shell under the nested Windows sandbox. It produced no edits. Recorded the blocker and added a preflight check. Continued implementation in the existing desktop session.

Implemented Bengali number normalization and selected abbreviation expansion. Twelve offline fixtures passed. The separate MMS and Zipformer run produced the three target phrases in [speech evaluation](docs/SPEECH_EVALUATION.md). Full date, unit, phone and listener coverage remains open.

Read [implementation status](IMPLEMENTATION_STATUS.md) for historical evidence and [the coverage ledger](docs/FEATURE_PARITY_MATRIX.md) for acceptance status. A runner turn does not count as a verified feature.

## 2026-12-20 · Windows 0.2.0 preview

[Windows CI](https://github.com/zakariaIslamjibon/voiceJibon/actions/runs/50635377933) passed. [Four public assets](https://github.com/zakariaIslamjibon/voiceJibon/releases/tag/v0.2.0-preview.1) matched local copies. Upgraded the development machine from 0.1.0. No previously hashed data files changed. Verified both package digests and 7,950 installed files. The local build predates the acceleration commit and embeds the earlier revision suffix. The installed worker passed bilingual synthesis and recognition with isolated test packs. On synthetic English takes, one CUDA epoch reduced held-out loss from 0.30303 to 0.30190. The trained profile generated new speech. Live feed and offline desktop tests passed together (16). See [limitations](KNOWN_ISSUES.md).

## 2026-12-20 · Development controls

Codex CLI 0.179.0-alpha.5.1 on Windows 11 successfully returned a test marker from an earlier read-only thread using its explicit ID. The fresh-session subagent flag was rejected on resume and is now omitted there. A second PowerShell start returned code 2 while the lock was held. Stop interrupted a test process, code 3. Resume with verification enabled passed lint, seven runner checks, isolated Python tests, Release build and desktop tests. No product coverage is inferred from development controls.
