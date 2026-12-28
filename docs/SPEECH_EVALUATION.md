# Bilingual speech round trip

## Four new coffee shop contexts · 29 December 2026

The packaged Core Voice engine read four new Bengali contexts for opening, returning, closure and finding a shop. Each was tested on both speakers. The phrase editor's output কফি শপ went through the mixed route and the same text through the Bengali route. All eight pairs had equal frame counts. Unprompted Zipformer recognition matched the exact phrase in 3/8 mixed-route results and 4/8 Bengali-route results. Both routes returned সব in place of শপ in the opening and closure examples on both voices.

Two other spellings on the mixed route gave 4/8 exact phrase matches for কফিশপ and 3/8 for কফি শপ্. The 32 renders do not establish a universally preferable spelling or isolate recognition from synthesis errors. Keep the original English reading available. Four additional packaged-engine tests reproduced the two new mobile layouts on both voices with all digits in sequence.

## Held-out phrase and number checks · 29 December 2026

Four new contexts used please wait and science fair twice each. Each English PCM window was fixed across the two original Swara voices. Eight original readings and eight separate synthetic conversion controls produced 16 switches per group. With the thresholds below, combined low activity was 0–70 ms for originals and 100–170 ms for the conversion controls. Adjacent sample jumps were zero. The 710 ms sentence and 985 ms paragraph pauses added no gap at an in-sentence switch. Four separate synthetic conditioned renders through the private pipeline completed with 60,588, 57,292, 58,396 and 64,536 frames. No personal reference was used.

The soft consonant guard retains a frame before a short burst above the first-difference threshold of 0.0015, including at a partial cut frame. All 60 original and 24 converted cached windows matched the earlier processed samples. Synthetic weak bursts at either edge are covered separately. These comparisons check for unwanted changes on these fixtures. They do not measure listener preference.

Across 36 unprompted Bangla Zipformer spelling probes, NFC-normalized matches for প্লিজ ওয়েট were 1, 0, 1 and 0 of four per candidate. For সাইন্স ফেয়ার they were 0, 0, 0, 3 and 2 of four. Neither phrase was assigned an automatic reading. For the native coffee shop and small cup example, four language switches became zero. The male result matched the intended Bengali words. Recognition returned সব for শপ on the female take. Recognition alone cannot identify which model caused the difference.

The final isolated Python suite passed 355 tests with 42 skipped. Separate installed-model tests passed 57 focused speech and bilingual cases. A 4,574-character render interrupted at 85 percent retried to 9,202,975 frames (417.368 seconds). A cancellation at 79 percent retried to 1,241,909 frames. The expanded digit test matched all 18 synthetic targets across the two original voices, including the new 4-3-4 and 5-2-2-2 layouts. Assertions score the digit sequence independently of its label.

## Fixed English phrases between Bengali clauses · 29 December 2026

Six original synthetic sentences used coffee shop, small cup, please wait, first class, science fair and stop sign. Tiny Swara F and M with Piper produced twelve mixed readings. Each had three fragments and the final frame count equalled their sum. No configured sentence or paragraph pause was inserted at a language change. Independent renders of the English phrase varied in length.

For the controlled comparison, reuse the same English model window per phrase and vary only the Bengali narrator. All six English PCM pairs were identical after export. Across 24 switches the adjacent boundary samples matched. A quiet frame required standard deviation below 0.003, absolute peak below 0.0135 and first-difference deviation below 0.0015 in a 220-sample frame at 22,050 Hz. Count consecutive quiet frames outward on both sides of each join. Combined low activity ranged from 0 to 70 ms. These values depend on the thresholds and do not establish perceptual silence or speaker continuity.

Separate local examples used project-specific Bengali spellings for coffee shop, small cup, first class and stop sign. On each voice, the four mixed sentences had eight language changes. With the spelling rules each sentence used a single Bengali fragment. The rules affect pronunciation and can change meaning in other contexts. In exploratory playback, please wait and science fair were less clear with the first spelling candidates. Neither was included in the example dictionaries. No global dictionary, voice setting or trimming threshold changed.

The follow-up measurements above reuse the same English windows. Keep original and converted readings separate.

## Core Voice mixed reading · 29 December 2026

The native editor rendered the same synthetic script three times with Tiny Swara M and Piper. The script included a Bengali sentence containing ছোট্ট, an English ticket instruction and a Bengali ২৫–৩০ minute range. The original text and three takes survived a cold restart.

| Reading style | Rate | Sentence gap | Paragraph gap | Rendered WAV |
| --- | ---: | ---: | ---: | ---: |
| Calm | 0.85× | 400 ms | 850 ms | 9.737 s |
| Storytelling | 0.95× | 300 ms | 650 ms | 8.579 s |
| Lively | 1.15× | 150 ms | 300 ms | 6.866 s |

These are measured file lengths from one run. The gaps are requested settings. Rate and gaps changed together. In a separate installed-model test the male Bengali route retained English audio and both pause controls. The English speaker is still distinct. No listener judgment, learned emotion or cross-language identity claim follows from timing.

## Shared units and double stops · 28 December 2026

The phrase আজ ৩–৫ km যাব। previously split into Bengali, English km and Bengali. The reader now uses one Bengali span with the original end position. Explicitly written forms of ৩–৫ km and ২৫–৩০ মিনিট produced the same model tokens as the compact forms. Zipformer recovered both quantities and units from both original Swara voices (4/4). Tests cover unsigned decimal and grouped endpoints, separate English sentences, malformed groups, identifiers, dates, hyphens and filenames.

For ছোট্ট the phonemizer emitted two retroflex stops but the installed fallback reduced them to one. Four exploratory sentences across two voices gave 0/8 exact target words. Keeping both stops gave 6/8, rising to 8/8 with a rounded final vowel. Six additional sentences gave 0/12, 10/12 and 12/12 respectively. In six further unseen sentences, the production rule improved exact target presence from 0/12 to 12/12. Only the standalone word and matching phoneme sequence on the affected inventory are eligible. The installed inventory, other double stops and user text stay unchanged.

For ফিরব, four contexts across both voices gave 4/8 exact results and four ফিরবো readings. Three alternate inputs also scored 4/8 each. No rule changed. All counts refer to automatic Bengali recognition. Listener preference, fluency in mixed English sentences and conditioned voice similarity remain unevaluated.

## Project pronunciation and price punctuation · 28 December 2026

Swara female and male produced the same model inputs as the corresponding taka-sign controls across five paired price forms. Local Bengali Zipformer found চায়ের দাম পঁচিশ টাকা পঞ্চাশ পয়সা in 10/10. Isolation tests cover malformed amounts, unsupported pairs, source positions and English sentences.

Two contexts per candidate and two original Swara voices gave 38/40 exact target words for ten candidates. The misses were আজবাস and ব্যাঙ্ক. In two fresh contexts per remaining candidate the score was 31/32 with মিসেজ for মেসেজ. Keep bus, bank and message out of automatic substitution. The seven retained words scored 28/28 in each set. These are selection results, not an independent accuracy estimate. Project rules and an explicit choice take priority over defaults.

Three local paired controls used the original mixed text and an explicitly Bengali spelling of the selected words. Within-sentence language changes fell from six to zero in each pair, while a standalone English sentence retained English synthesis. The Bengali recognizer misheard that English sentence. Listen separately for pace, pronunciation, voice changes and intelligibility. The experiment does not rate naturalness or validate a personal voice.

## English words at mixed boundaries · 28 December 2026

Whisper Tiny Q5_1 found all five targets (meeting, The Reading Room, train, Take your time and Please check) in complete English sentences on both routes. For isolated windows it found 4/5 original and 2/5 converted. Adding 5,512 quiet samples per side for diagnosis only gave 4/5 and 3/5. The full mixed scripts scored 4/5 and 2/5. Recognition can mistake Bengali for unrelated speech. No global Piper settings were changed to fit the recognizer.

The five English controls lost no leading samples at the join. Converted controls also lost no trailing samples. Take your time was its own sentence and was already misrecognized before joining. Two successive low-level English frames in a proposed cut now protect weak sounds. At an abrupt converted language change a 12-sample ramp eases the onset without moving any word.

Compared identical model windows from 14 synthetic scripts with the join code at 27213b2. Across 30 converted switches the largest absolute adjacent-sample step at a boundary fell from 0.05986 to 0.00763 on a scale of -1 to 1. Four onsets changed. Converted durations were unchanged. Across 30 original switches one coffee shop ending retained 880 additional samples. This measures discontinuities only. Speaker similarity and naturalness still require human evaluation.

The cached Whisper decoder resets the language on every call, including after translation. An empty language requests detection without looking up auto as an identifier. The ten mixed inputs produced identical transcripts to the prior run with zero unknown-language warnings, down from ten. Some detections were still incorrect.

## First word after an English turn · 28 December 2026

The train example retained একটু before conversion. The converted window alone was transcribed as হেডটা, before any switch treatment. Four more conversions of that same synthetic input recovered একটু only once. A zero-noise converter trial repeated exactly but gave একটা. No converter setting was changed. Across eight unrelated phrases beginning with একটু the original and both conversions matched 8/8 and 16/16. ফিরব and ছোট্ট often returned ফিরবো and ছোট even in the source. The alternate ছোট্টো did not consistently recover the intended form. These spellings were left alone.

For a Bengali fragment starting with একটু দেরিতে followed by another word in the mixed reference path, the adapter now keeps the k and retroflex stop together. It changes only the pronunciation sent to Swara. In five exploratory phrases the first two words matched 10/14 before and 14/14 after. Six other phrases tested twice each yielded 12/12 for both forms. Two synthetic Swara M references and the same local OpenVoice and Bengali recognizer were used throughout. These counts concern the two target words only. The regression checks the actual model input separately from variable speech recognition. No inference about a human speaker follows from this test.

## Mixed reference timing · 28 December 2026

VJ-09.01. Two synthetic Tiny Swara M references were used in the local OpenVoice worker. Each window received the same average of both encoded references. The original bilingual route still uses Swara and Piper without a reference. No personal samples, speaker training or identity grading were involved.

The conversion now sees the complete source. Only the converted speech is joined, with no overlap. Edges retain about 80 ms before a word and 120 ms after one where available. A comma or other deliberate clause ending protects the tail. The converter does not get the original Swara low-frequency exception. Same-language and sentence boundaries do not trigger this treatment.

Compared exactly the same converted windows before and after the join, independently of model rerender variation. Quiet time sums consecutive 220-frame edge windows below a standard deviation of 0.008 and an absolute peak of 0.036. The sentence and paragraph pauses were separate. Each finished comparison was checked against the recomposed PCM within one 16-bit unit.

| Mixed scripts | Changes of language | Mean quiet before | Mean quiet after | Shorter | Selected Bengali tokens before and after |
|---|---:|---:|---:|---:|---:|
| Six exploratory | 15 | 229.5 ms | 150.3 ms | 13 | 24/24 each |
| Eight additional | 15 | 264.7 ms | 168.9 ms | 15 | 32/35 each |

The initial 80 ms tail yielded 31/35 on the additional scripts. In one train sentence আজকের became আজকে in the transcript. The isolated fragment was recognized correctly both ways. Retaining another 40 ms restored the target in context. The additional scripts informed that adjustment, so these results are not an independent generalization score. The three persistent differences were ফিরব → ফিরবো, একটু → হেডটা and ছোট্ট → ছোট. Exact token presence does not score English words, perceived naturalness or speaker match. The Bengali recognizer can itself make mistakes.

## Bengali genitives and BDT amounts · 28 December 2026

An exploratory 56-recording comparison of alternative Bengali YA forms recovered চায়ের but introduced a new error for খেয়েছি. A separate set of 48 recordings included seven contexts for চায়ের, মায়ের, পায়ের and গায়ের. Exact target words in those contexts improved from 0/14 to 14/14 across both local voices. Restricted the single-letter representation to those four standalone words. The installed test also checks distinct phonemes against চার, মার, পার and গার. In eight further mixed recordings the Bengali targets were present, including unchanged হয়েছে and খেয়েছি. The Bengali recognizer is unsuitable for scoring the adjacent English.

A repeat of the earlier RRA test transcribed ছাড়ে as ছাড়েই. Across five runs of three scripts in each voice, that sentence had 8/10 exact targets. The two other contexts each had 10/10. For the variable sentence the regression now checks that the model receives the e vowel followed by a space and distinguishes ei. The two independent recordings still require the exact whole word. The two recognition discrepancies remain unresolved.

Ten local BDT renders covered four scripts in both original Swara voices and two mixed scripts. All matched the corresponding taka-sign model input. Both prefix and suffix tea price readings returned পঁচিশ টাকা পঞ্চাশ পয়সা in both voices. There was variation at the end of a separate price followed by আজ. Three local samples were generated with the four-word correction. No listener or speaker similarity score was inferred.

## Bengali RRA and dependent vowels · 28 December 2026

In 14 local readings with discount phrases, varying the number format left the same final-word ambiguity. At the phonemizer boundary, ছাড়, ছাড়ো, ছাড়ে and ছাড়া collapsed to identical inputs. In normalized text the engine can receive RRA as two code points. The local adapter now passes the equivalent single letter to the phonemizer when a supported vowel sign immediately follows. The stored script and mixed offsets keep their original representation. The four inputs are now distinct. The bare word ছাড় is unchanged and can still be misrecognized.

The exploratory comparison used 16 phrases, two local voices and two forms. A broader candidate included RHA, which did not recover the tested target and was excluded. The deployed RRA rule was evaluated on 16 different phrases in both voices. An exact whole-word match after NFC normalization and terminal punctuation removal rose from 20/32 to 29/32. Eleven targets improved and two lost their exact match. The remaining misses included গাড়ী instead of গাড়ি, a lost সিঁড়ি and a changed দাঁড়িয়ে phrase. These results measure machine transcripts only.

Separate installed-pack tests recovered দাঁড়ান, পড়ুন and ছাড়ে in six of six recordings and retained five timetable readings. Three local Bengali and English sample readings used a story, a meeting and a discount. They were checked for valid, non-silent mono audio at 22,050 Hz and both language routes. No personal audio was used.

## International phone prefixes and spaced percentages · 28 December 2026

The synthetic (+880) prefix previously became a cardinal amount in Bengali. The two original Swara voices retained all target digits in seven cases each. The same international sequence with plain, parenthesized country and parenthesized network prefixes retained the plus in all six Bengali transcripts. Nine further local mixed renders covered an English lead-in, a Bengali lead-in and Bengali numerals after English. Within each set of three the model inputs matched and there was exactly one language switch. Render lengths varied. English pronunciation was not rated.

In both Bengali voices the local recognizer retained 25 percent as words or numerals and 2.5 percent as words. In আজ ২৫ % ছাড়। the last word was transcribed as ছাড়ো or ছাড়ে. No change was made to that word. Short percentages, decimal precision, script positions, identifiers, broken groups and line boundaries have separate text checks.

## Punctuation around a complete measure · 28 December 2026

Five synthetic Bengali phrases containing a quoted or parenthesized Latin unit previously switched twice per phrase and failed in Bengali-only mode. The same five inputs now each produce one Bengali span. Five matching punctuation pairs around ৫ kg produced the same local Swara token and stress sequences as the full Bengali control. The installed test rendered ten measure scripts with both voices, including quoted speed and parenthesized volume. Both quoted speed recordings retained আশি কিলোমিটার in local recognition. These checks do not measure preference or speaker similarity.

## Speed and distance controls · 28 December 2026

In four new contexts per value with both original Swara voices, Zipformer returned পাঁচশো পঁচিশ for 525 metres in 8 of 8 recordings. Kept that reading unchanged. The recognizer returned আশি for 80 km/h in 3 of 8 recordings. The male voice often produced an আশিয়া transcript. Putting the time unit first retained this error in all six male controls.

In a further comparison of six scripts in two voices, a phonetic join recovered the target number in 12 of 12 readings and a comma in 1 of 12. The selected change removes the space token between the two stressed words only in the expanded speed phrase আশি কিলোমিটার প্রতি ঘণ্টা. The draft, normalization output and source offsets remain intact.

On four unseen Bengali scripts with both voices, the target আশি কিলোমিটার appeared in 3 of 8 baseline and 8 of 8 revised transcripts. Four separately rendered mixed scripts retained the phrase in all four before and after. Only the Bengali target was scored. A separate installed-pack test exercised 16 recordings, including shortened measures with suffixes. The recognizer sometimes separated কিলো গ্রামের or printed ২৫০ as digits. These diagnostics cannot establish perceived fluency, speaker identity or accent.

## Metric symbols and spoken hundreds · 28 December 2026

In 15 before and after local Swara F and Piper readings, the number of within-sentence language switches fell from 22 to 5. Sixteen further readings covered eight Bengali measure scripts with both original Swara voices. The expanded model text matched the explicit Bengali controls. In a separate installed-pack check the encoded input also matched for 250 mL, a distance with a grammatical ending and 80 km/h.

A first 250 mL transcription lost the hundred in the male voice and returned an isolated consonant in the female voice. Compared six phrases with two hundred endings in each voice (24 recordings). The longer ending retained দুইশো পঞ্চাশ in both 250 mL contexts and both voices. Use this ending only in the supported quantity contexts in addition to prices, degrees and exact hundreds. Counts such as 101 people retain their earlier form.

The change did not fix every transcription. The female 525 m control returned পাকশ পঁচিশ, the male 120 km control returned একশ বিশা, and the male 80 km/h result included আশিয়া. The female 250 mL result also changed a preceding word. The recognition output is a diagnostic, not a correction to the manuscript or a listener rating.

## Mixed digits and quiet transitions · 28 December 2026

Rendered the same 14 mixed readings and eight Bengali controls in each of two original Swara voices before and after the number changes (30 pairs). The mixed set used the original Swara F and Piper pair. The controls included two ordinary counts, a date and a distance. For each voice, Zipformer matched the requested digit subsequence in 1 of 5 labelled or mobile readings before the change and 5 of 5 after. The fixtures cover a PIN with a number label, a 3–3 code, a 2–2 OTP and local and international mobile formats. The recognizer also wrote the word for code as কোট in a date control. This comparison measures a particular synthetic set and does not establish real-world accuracy.

Compared the previous and final join logic on the same unmodified fragments of 24 readings. At each language switch inside a sentence, measured contiguous low-energy edges in 110-sample windows at 22,050 Hz with a standard deviation threshold of 0.01. An intermediate detector increased nine gaps and was rejected. The final detector checks energy above about 100 Hz for a drifting Swara onset, retains peak and consonant guards, limits cuts to a quarter per edge and keeps clause endings. The signal used for detection does not replace the source audio.

| Internal gaps across 43 switches | Previous | Final |
| --- | ---: | ---: |
| Mean | 158.4 ms | 145.8 ms |
| Median | 139.7 ms | 119.7 ms |
| Maximum | 444.0 ms | 354.2 ms |
| Longer than 200 ms | 11 | 8 |

Twelve gaps shortened and 31 did not change. The speakers are still different. These measurements cannot establish perceived naturalness. Test the opt-in reading against its Bengali control in [Windows verification](WINDOWS_VALIDATION.md).

## Titled Bengali initials and local WAV checks · 27 December 2026

Compared eleven synthetic scripts before and after the change with Tiny Swara F and M, yielding 22 pairs. Two to three Bengali letter names after supported titles stay with a same-line name. For example, ডা. এ. কে. রহমান no longer receives sentence pauses after each initial. Periods become equal-length spaces in the spoken copy only. The number of 9,261-frame gaps fell from 36 to 8. That removed 28 unintended 420 ms pauses while retaining the controls, real sentence breaks and 11,686-frame paragraph gaps. One title-free abbreviation and a split-line case deliberately kept their original boundaries.

The separate installed-model check used three additional scripts in both voices. The first had no inserted break, the second retained one 420 ms pause and the third one 530 ms paragraph pause. The recognizer returned আরিছ for আর এস and হে কে এম for এ কে এম in two female-voice readings. The male-voice readings retained the indicated initials in these two examples. No change to the recognizer, original spelling or listener rating follows from this test.

PCM checks reject missing samples, invalid data sizes, duplicate data, inconsistent byte rates and block alignment. A padded metadata chunk and a valid extensible PCM file retained the original digest. A non-PCM subtype was rejected. A native player check retained the selected recording after a truncated file. These checks cover local audio integrity and signal levels. They do not measure perceptual quality.

## Bengali and English inside a sentence · 27 December 2026

Compared the same original Tiny Swara F and Piper samples before and after processing. Twelve mixed readings contained 28 changes inside a sentence. Two single-language controls kept identical samples. To measure the low-energy interval around each join, use 110-sample windows at 22,050 Hz and a standard deviation threshold of 0.01. For level differences, compare the two active sections using a 0.02 threshold. These are signal measurements, not judgements of naturalness.

| Measurement | Before | After |
|---|---:|---:|
| Mean low-energy interval | 246.6 ms | 131.5 ms |
| Median interval | 225 ms | 113 ms |
| Longest interval | 521 ms | 322 ms |
| Mean absolute active level difference | 1.38 dB | 0.53 dB |
| Largest difference | 4.22 dB | 1.99 dB |

Only adjacent language changes in the same original mixed sentence are eligible. The engine keeps a margin around detected activity, protects sharp or noisy consonants, limits attenuation and tapers quiet internal edges. It does not crossfade words or mix voices. Distinct timbres and longer residual pauses remain audible risks. The local four-test pack run included the long cancellation and retry case, internal switches, two monolingual controls and exact sentence and paragraph budgets.

A project opt-in read office in Bengali within আজ আমি office থেকে বাসায় ফিরেছি।. The mixed narrator and the direct Bengali spelling produced one Bengali model input each. Both lasted 55,743 frames and both independent Bengali transcripts returned আজ আমি অফিস থেকে বাসায় ফিরেছি. Their waveform correlation was 0.98011. Initial byte equality between two fresh syntheses failed. Repeating exactly the same Swara input twice also produced different samples. The saved take itself must still export exactly.

For each of the twelve mapped words, substituted its Bengali form into তিনি এখন {} কথাটি বললেন। and আমি আজ {} শব্দটি শুনেছি।. Tiny Swara F and M produced 48 finite local recordings. The exact NFC-normalized word appeared as a whitespace-separated token in 43 of 48 Zipformer results (21/24 F, 22/24 M). The exceptions were file once, email twice and project twice. This measures recognition of the target token only. It is not a pronunciation rating.

Thirty further recordings used three different sentences per voice. File matched 6/6. Project matched 3/6 for প্রজেক্ট and 4/6 for প্রোজেক্ট. Email matched 4/6 for ইমেইল and 5/6 for ইমেল. Both project spellings and both email spellings crossed over in recognition. No automatic spelling change was justified by this small comparison. Use project rules to choose a preferred reading.

For nine paired real narrator requests, Mr., Mrs., Ms. and Prof. before names on the same line previously inserted six unwanted 9,261-frame pauses. All six were removed. One real sentence pause remained in the two-sentence fixture. A line break retained 11,686 frames, and a lowercase time unit and filename retained their full stops. The parser preserves source offsets and uses a restricted name pattern. Names and honorific pronunciation still require listening.

## Mixed language measurement routing · 27 December 2026

Recorded 12 mixed narrator requests before and after the routing change. In six spaced measures an English label formerly pulled the following number into the English voice. Now Tiny Swara reads the number with the Bengali unit, including decimal kilograms, kilometres, metres, millilitres and centimetres. For example Weight 5.5 কেজি and its joined equivalent both sent পাঁচ দশমিক পাঁচ কিলোগ্রাম to Swara. Both versions of the distance example sent একশো কিলোমিটার. Each retained the original source offsets. All six other inputs kept their earlier route, including English-only weight, a product version and an unlabeled count. All 12 final files were finite and below full scale. None contained a 3,000-frame silent run with a 420 ms sentence setting. Bengali recognition recovered the target quantities on the changed examples. English labels were not scored using the Bengali recognizer. Mixed speaker continuity requires listening.

## Bengali name titles and exact hundreds · 27 December 2026

Used the same local Tiny Swara F and M packs with Bengali Zipformer before and after changing the speech front end. Four same-line dotted title phrases across two voices previously produced an unintended 9,261-frame gap at 22,050 Hz. After the change none had that gap. The recognizer returned মোহাম্মদ in eight of eight readings, previously zero of eight. Both the existing মোঃ form and the fully spelled name kept their phrase durations in both voices. One transcript still varied in the spelling of Chattogram. The input is a synthetic fixture. No listener score is inferred.

In a separate comparison the short ending of an exact hundred often disappeared before a counter or measure. Nine numeric sentences were read with both voices. The intended quantity was present in 2 of 18 transcripts before and 18 of 18 afterwards, counting equivalent number words and digits. Examples included 100 people, 100 books, 200 passengers, 300 trees, 500 metres, 700 kilograms and 1,500 residents. These are narrow machine transcript checks. Other words and punctuation are outside the score. Compound counts, explicit codes and leading zeros have separate text regressions.

Six new phrases followed the initial comparison. All six name readings across three phrases and both voices recovered the full title. Both voices retained the target quantities for 400, 600, 800 and 900. Both shortened বিদ্যালয়ে in recognition. The new phrases do not establish general accuracy. On actual Windows exports the recognizer returned the project dictionary expansion, both name titles and the distance units. It used মুহাম্মদ in one case and split the words for 200 in another.

## Bengali contrast checks · 27 December 2026

Compared six written Fahrenheit sentences in both voices, once with the original spelling and once with an explicit consonant join in the isolated test text. The complete contiguous unit appeared in 1 of 12 baseline transcripts and 3 of 12 variants. Many split the word into two. The 98.6 case still missed the end in M. No variant was promoted. All 24 files were finite, with peaks below 0.95. See the earlier symbol and token test for the numeric input. Recognition spelling alone is insufficient grounds for a pronunciation override.

In three pairs of sentences beginning with সকালে and সকালেই, the recognizer returned the intended first word in 11 of 12 readings across two voices. The first voice still added the final vowel before the dew-covered grass phrase. The phonemizer distinguished the two words. No global replacement was made. Listener evaluation remains open.

## Bengali speech and conversion · 27 December 2026

Local original voices only. Four dialogue inputs previously missed a requested 420 ms break. Joined Bengali sentences, closing quotes, questions and a Bengali to English transition now each yielded 9,261 silent frames at 22,050 Hz. A spaced control already worked. Zero added no gap. A quoted sentence with CRLF used one 650 ms paragraph gap of 14,332 frames. Displayed input and source offsets stay intact.

For ১৪:৩০টায় the local Bengali recognizer changed from চৌদ্দ টা ত্রিশ মিনিটে to দুপুর দুইটা ত্রিশ মিনিটে. The timetable test also recovered the intended phrases at 17:00, 19:15, 21:10 and the unchanged morning reading. These are five local Tiny Swara and Zipformer probes.

The 24 kHz converter uses 147 phases and a 128-tap windowed sinc. At 1, 5, 8 and 9.5 kHz the gain error on synthetic tones was within 0.002 dB, previously about −3.01 dB at 8 kHz. A rejected 11.7 kHz tone measured −96.06 dB versus −4.78 dB. Reused the same saved model output for each A/B pair after independent generations differed. Both versions yielded 86,084 and 72,442 frames for the two voices with unchanged machine transcripts. One voice still returned সকালেই for সকালে. Converting in double precision once reduced filtering time from roughly 16 to 7–8 ms for these clips. Linear interpolation had lower CPU cost.

The bundled Bengali phonemizer dropped a vowel in সেলসিয়াস. Comparing four phrases across two voices, the original spelling produced the full unit in one of eight machine transcripts. The expanded phonetic spelling produced it in eight of eight. The substitution only affects the standalone word at the Tiny Swara phoneme boundary. A separate 100-degree probe exposed a shortened hundred. Using একশো before degrees fixed it. Final tests compared written numbers and symbols at model token level. Both voices returned the full number and Celsius for 32, 28.5 and 100. Both recovered the number and degrees for 98.6 °F but neither consistently returned the full Fahrenheit spelling. Keep this open. Machine recognition cannot establish perceived quality, dialect fidelity or listener preference.

## Original paragraph restart and Bengali units · 27 December 2026

A fresh isolated Tiny Swara and Piper batch contained one Bengali and one English line. After a controlled interruption the second job already had a complete WAV. A new desktop process resumed the same request. Independent decoding matched all 43,512 frames in the earlier take and all 27,392 frames in the selected export to their respective pre-interruption PCM identities. The first exploratory pair yielded 43,512 and 28,160 frames. Each run was compared to its own source.

Dotted forms for distance, mass, length and speed passed six single-sentence and mixed-script offset fixtures plus identifier checks. Separate Tiny Swara synthesis with Bengali Zipformer recognition returned the expected three kilometres and five kilograms in two examples of 83,261 and 56,919 frames. The recognizer split the kilogram compound into two words. The initial exact transcript failed. The acoustic test now accepts that specific space while the text test requires the joined spelling. These measurements do not establish perceived quality or general abbreviation support.

## Listening positions and speaking speed · 27 December 2026

All inputs were synthetic. These are execution, signal and persistence checks. They do not establish naturalness or intelligibility.

- The opt-in late cancellation test in test_bilingual.py used local Tiny Swara and Piper with a 783-character CRLF script. The ten source offsets were 205, 308, 516, 630, 658, 677, 705, 734, 751 and 783. Cancellation at 79% after 1,910,486 bytes left only the previous byte-identical take. The retry returned 1,242,677 frames and at least four gaps of 370 ms or more. The earlier exploratory run returned 1,248,821 frames. Compare each export with its own recording.
- The desktop used six repetitions with Windows editor line breaks, 4,679 characters, 125 ms sentence pauses and 370 ms paragraph pauses. A separate interactive Save As export after reopening matched 7,533,716 frames. The bookmark case matched all 7,533,204 frames of its own take after a jump to frame 1,813,612. Both used 22,050 Hz mono audio.
- A fresh native rate test changed the speed slider, generated both takes, switched projects, exported the selected faster take and reset to 1.00× without replacing it. Independent decoded WAV comparisons matched every frame.

| Original narration | 0.80× frames | 1.25× frames | Selected export |
|---|---:|---:|---|
| Piper English | 68,608 | 53,248 | Exact |
| Tiny Swara Bengali | 102,548 | 65,621 | Exact |
| Mixed Bengali and English | 179,221 | 120,790 | Exact |

Speaking speed changes model timing. Sentence and paragraph pauses remain separate. MMS and Auto stay at natural speed. Full-book endurance, abrupt storage failures and listener checks remain open.

## Selected reading and price checks · 27 December 2026

A fresh editor used Tiny Swara and Piper to read a mixed Bengali and English script twice at 1.00× and 1.08×. The selected first take, two recordings, saved comparison, draft and 250/550 ms pauses survived a project switch and process restart. The audition, synthetic OpenVoice conversion and speech mix left the saved script choice intact. The mix WAV matched its separately rendered master.

After restart the desktop exported the same take in six formats. The independent history check in scripts/verify_speech_audio.py read the project, selected ID and comparison from the isolated database. At 22,050 Hz, all files decoded to 83,224 frames. WAV, FLAC, AIFF and ALAC in M4A were sample-exact. MP3 at 128 kbps and OGG Vorbis quality 6 correlated at 0.996275 and 0.987470. On this same take, the previous defaults measured 0.922518 and 0.961221 with the FFmpeg decoder. Higher bit rates can increase file size. These measurements cover signal integrity. Perceived quality needs a listening test.

The Bengali front end recognizes explicit decimal taka amounts, including a trailing currency word with ASCII digits in a mixed line. A local recognition probe dropped the hundred ending in four of five short-form price examples. The longer form retained the hundreds in all five. Only the monetary rendering changed. Fifteen isolated cases checked grouped amounts, decimal fractions, offsets and ambiguous identifiers. In five separate Tiny Swara renders, Zipformer returned the expected full monetary phrase for 125.50, 225.50, 500.50, 700.50 and 360.50. Sample counts were 72,677, 69,149, 70,796, 70,560 and 71,736 respectively. The stored script remains unchanged. Human listening and other engines need independent qualification.

## Independent pauses, Bengali words and speaker assignment · 25 December 2026

### Speech timing

At 22,050 Hz the engine inserts floor(rate × milliseconds / 1000) silent frames. A line break replaces the normal boundary gap. Empty lines and language switches add no extra pause. Linked older drafts follow the sentence setting. A separate setting of zero survives draft and backup recovery.

In a fresh native preview the original Bengali, English and mixed projects each produced these four settings. All 12 exported WAVs matched their selected library PCM. The long zero runs were identical across the three voices for each setting.

| Sentence ms | Paragraph ms | Inserted frames in order |
| --- | --- | --- |
| 0 | 0 | none |
| 0 | 400 | 8,820 |
| 200 | 0 | 4,410 |
| 250 | 550 | 5,512 then 12,127 |

Swara produced 100,196 frames without added gaps and 117,835 at 250 and 550 ms. Piper varied between independent readings. A separate real-model check recorded all three incoming speech lengths in each render and matched their sum plus the requested silence exactly for 12 cases. The isolated fixtures additionally compare exact PCM across language changes, chunks, line endings and blank lines. The independent local fixture sweep covered 405 combinations. Silence insertion does not measure perceived naturalness.

### Bengali transcription

The previous ordinary Zipformer pass on six synthetic Swara and noncommercial MMS recordings had two label errors in 50 words. With explicit Bengali terms for code, phone, PIN and zero, all 50 words matched after Unicode normalization and removal of terminal punctuation. A separate repeatable six-recording test with seed 2026 went from three word errors to zero. The seed belongs only to the isolated test process.

A wider check used 12 ordinary MMS recordings from two seeds with two renders of three lines per seed. Four explicit hints reduced 11 word edits in 100 words to three. Two PIN labels and a spelling of zero still differed. The experiments overlap and should not be pooled. Inserting a dash produced ten edits without hints and added over 12 seconds across the recordings. Splitting the label and adding 120 ms produced 13 edits. Neither change was adopted. No training data or model weights changed.

The ordinary path keeps four search paths. A hinted request uses ten and optionally decodes the region again with missing terms. The result and times come from the same pass. The second pass must add a match without losing previous matches. Hinting can introduce errors or move estimated boundaries. An exploratory run shifted one start by 400 ms. The comparison measures synthesis followed by recognition on synthetic clips. Human speech, pronunciation and accent quality remain ungraded.

A WinUI transcription retained five word starts after reopening. Unspoken hints were absent from plain text, SubRip, WebVTT and JSON. The decoded word clip matched frames 25,578 through 34,398 exclusive. A subsequent studio crop matched 5,733 frames.

### Speaker group assignment

A synthetic Tiny Swara recording and local OpenVoice converter exercised three Bengali cues. Cancel retained the first cue. Applying the selection to the matching speaker changed the other matching cue only. Undo, redo and source reset passed. The exported 161,290-frame dub matched its stored take and the original duration. All three speech windows contained signal and intervening silence and the tail were zero. This measures routing and timing only. There is no speaker identification or human identity score.

## Bengali abbreviations after digits · 24 December 2026

Before correction the joined form ৩কিমি. lost its expansion and incorrectly ended the sentence. Tiny Swara F generated 83,261 samples for ডা. রহমান প্রতিদিন ৩কিমি. হাঁটেন। and local Zipformer returned ডাক্তার রহমান প্রতিদিন তিন কিলোমিটার হাঁটেন. Isolated checks cover joined and separated measurements, closing punctuation, suffixes, English and Bengali source offsets. An MMS trial with the separated form also returned the expected distance but misrecognized other words. These checks cover selected abbreviations only. After both number and unit edits, 84 isolated tests passed with 15 optional skips. The separate model suite passed 12 tests in 30.34 seconds. Both runs retained the Starlette test-client warning.

## Bengali mobile and code readings · 24 December 2026

The Bengali preparation step now retains a grouped mobile number or short labeled code as one span. Normalized digits retain leading zeros and source offsets. The isolated Python run passed 83 tests with 15 optional skips. A separate local model run passed 12 tests in 34.42 seconds. Both runs reported a Starlette test-client deprecation warning.

For synthetic examples the original Tiny Swara F runs produced 45,629 frames for a four-digit code, 111,720 for a grouped eleven-digit number and 60,682 for a leading-zero example. Zipformer returned all the expected digit strings. A separate noncommercial MMS run also preserved the digit sequences, but Zipformer returned কো for কোড and তিন for পিন. This test cannot attribute a label error to the synthesizer or recognizer in isolation.

The Windows app generated the grouped example, kept the original Bengali digits and spacing, and selected the same 5.07 s take after a cold start. This 111,720-frame WAV and a separate worker render had different samples. The selected Windows file was transcribed separately and returned the exact eleven digits. Model output is not assumed to be sample-repeatable. Other groupings and human intelligibility are unqualified.

## One spelling, two spoken words · 24 December 2026

The rulesNative preview used the same script in two projects, আমাদের গ্রামে একটি VJ আছে। The shared dictionary mapped VJ to স্কুল and the River project mapped VJ to নদী. Tiny Swara F generated both WAVs. Bangla Zipformer returned আমাদের গ্রামে একটি নদী আছে। and আমাদের গ্রামে একটি স্কুল আছে। respectively. The original scripts retained VJ. All eight native checks passed. Independent WAV comparisons matched 43,277 river samples and 43,983 school samples, including an independent restored copy of the river project. A new Windows process opened the restored and shared-rule projects and showed the correct pronunciation preview for each.

Release passed 228 tests with the optional live feed skipped. The rulesRegression review passed 55 native checks. Selected passage export again had 47,981 frames. WAV, FLAC, AIFF and ALAC matched every sample. MP3 and OGG correlations were 0.996365 and 0.998225. These examples test scope, persistence and spoken substitution. They provide no regional accent rating, phoneme control or human listening score.

## Identical audio and saved master protection · 24 December 2026

The combined isolated book and episode profile had 21 files. Independent WAV decoding and the native Find duplicates action both found eight pairs. The remaining five recordings were unique. Searching within the results, Show all audio and a second scan worked. An initial review exposed missing usage labels on complete masters. After correction the original and restored episode showed their respective project links and the restored master had no Remove local copy command. Rechecking 21 database rows, 57 relevant preferences and 21 WAV files found no changes. Release passed 226 tests with the optional live release feed skipped. Tests cover changed or corrupt inputs, missing files, different sample rates, private records, cancellation and saved book and episode links.

## Independent book and episode restoration · 24 December 2026

The productionRelease preview used both native menus and Windows folder and file pickers. First book produced a 1,117,407-byte backup and Script dialogue produced 742,818 bytes. Restore opened new projects and Open saved book and Open saved episode selected their independent masters. Both restored projects reopened in a fresh process.

The productions check in scripts/verify_speech_audio.py compared remapped IDs, section text, voice, order, locks, position, stored PCM digests and current selection. Book sections of 110,045, 73,823 and 94,849 frames reproduced the 278,717-frame master. Episode turns of 105,278, 54,067 and 25,856 reproduced 185,201 frames. Both copies matched their own originals exactly. Nine transfer tests passed, including a partially rendered book, persisting lock and position, duplicate restoration names, wrong workspace, reversed sections with an inconsistent master, reference refusal and a failed index write. Release passed 224 tests with one optional live feed skip.

## Script backup and restoration · 24 December 2026

The Windows preview used Back up script and the native folder chooser to save River revision to a 696,105-byte file. The Restore script file picker created River revision · Restored with three new audio IDs. The original stayed open. After closing and restarting the application, Open script selected the restored 6.89-second edit with Export enabled.

The backup mode of scripts/verify_speech_audio.py independently read the file and both projects from SQLite. Settings, Bengali text, selected index and all 151,881 original, 43,277 retake and 151,881 edited samples matched both sets of WAVs. Five isolated tests covered a second database, ordered comparison, an empty draft, private and changed recordings, refused overwrites, truncation, extra data, cancellation and a failed database write. Release passed 220 tests with one optional feed skip. The combined preview also reopened the revision, the saved episode and the book.

## Selected passage replacement · 24 December 2026

The insert02 native run passed 11 checks. Tiny Swara rendered a Bengali sentence three times in one reading and rendered the middle sentence again at pitch +2. The time range was chosen explicitly. The independent insert check decoded 151,881 frames. The replacement occupied the interval [50,627, 101,254), using a 43,277-frame take, a 7,350-frame allowance for silence and linear edge transitions of 110 frames. Every sample matched the independent calculation, including the unchanged prefix and suffix. The selected WAV matched the saved revision. This does not establish perceptual quality or automatic alignment.

Substitution of the source with another valid WAV left undo and playback intact. After repair, undo and redo selected the expected versions. Switching projects restored the edited recording. Copying just the SQLite main file for the restart fixture initially omitted pending WAL contents. A consistent SQLite backup restored both test projects and three recordings to the isolated release preview. Two new Windows processes reopened River revision with its 6.89 s edited take selected and export enabled.

Release passed 215 tests, with the optional release-feed test skipped. The final player changes were tested with new independent synthetic runs. The 10 book, 16 episode and 15 word checks passed. In insertBook, the reordered WAV matched all 278,717 frames in chapter order. In insertDialogue, the repaired episode matched all 185,201 frames. Each numbered chapter and turn matched its own current take. Durations refer to these runs only. The new word and range checks again matched 8,820 and 5,733 frames.

## Word and Studio crops · 24 December 2026

The isolated wordCrop01 native preview passed 15 checks with local Swara and Bangla Zipformer. **Save word clip** selected নদী from 1.160 to 1.560 seconds. **Crop selection** then saved 0.075 to 0.335 seconds from that clip. The independent words check in scripts/verify_speech_audio.py matched both saved versions and exported WAVs to the source frame intervals [25578, 34398) and [1654, 7387) respectively. All 8,820 and 5,733 samples matched. Undo and redo retained the source and transcript. The cuts verify that the selected audio survived, without rating the linguistic accuracy of estimated boundaries.

Release passed 208 tests with one live feed skip, including range validation, single-sample, buffer and rounded-end boundaries, changed input, cancellation and existing target protection. A separate Windows launch of the updated local developer preview reopened both saved masters from its isolated library.

## Local Bengali word positions · 24 December 2026

The adapter groups subword tokens only when the reconstructed words match the recognized text and observed starts increase within the cue. A missing time or ambiguous token keeps the ordinary cue without word locations.

The repeated Tiny Swara sentence produced starts at 0.00, 0.40, 0.88, 1.16 and 1.60 seconds, then 3.76, 4.32, 4.84, 5.12 and 5.52 seconds. A separate Windows run played the fourth word from 1.160 to 1.560 in a 1.963 second recording. The player stopped within two milliseconds of the next observed start. Nine native checks covered persistence, JSON, playback, splitting, merging, editing and undo. Estimated boundaries may include context or miss part of a word. Human alignment accuracy is unmeasured.

## Lossless exchange files · 24 December 2026

Both new formats went through the native Windows Save As dialog for the saved synthetic episode. All 185,457 decoded samples matched its source. The additional native speech suite passed 55 checks, including source mismatch protection for six formats. The dubbing and reading suite passed 24 checks. The three mixes each preserved 202,450 frames, including the quiet intervals of 5,512, 8,820 and 105,430 frames. File checks used libsndfile for AIFF and a separate invocation of the existing FFmpeg decoder for ALAC. No second ALAC implementation was tested.

| Source | WAV, FLAC, AIFF and ALAC exact sample counts | MP3 correlation | OGG correlation |
| --- | ---: | ---: | ---: |
| Selected Bengali passage | 47,981 | 0.996271 | 0.998219 |
| Revised bilingual dub | 202,450 | 0.991948 | 0.994197 |

Isolated tests covered truncated data, differing inputs, locked destinations, cancellation before replacement and rejection of unsupported extensions. The player continues to use 22,050 Hz mono.

## Project comparison recovery · 24 December 2026

Three original Tiny Swara F takes used the same Bengali script. The native dialog saved the middle take as A and the earliest take as B while the latest take remained selected. Six native assertions passed. A second project with identical text had no stored pair. Switching back restored the order. Playing B selected the correct 43,277 frames at 22,050 Hz for WAV export. The independent decoder compared B with the exported file and excluded both other takes.

A fresh process opened a copy of this isolated library. Windows automation read both original selections and exercised Forget pair and Save pair. Separate SQLite and WAV tests checked failed saves, changed and missing samples, unrelated and reference items, malformed data and project deletion. Physical listening and speaker similarity have not been assessed.

## Direct reading from the voice workspaces · 24 December 2026

Voice design and Voice remixing rendered the same Bengali script with original Tiny Swara F. The first automation attempt checked a disabled button before the text change was processed. The check now waits for the control to become enabled. Both the native review and a separate desktop launch generated a reading. The active speech project, its takes, text, pronunciation dictionary and delivery options survived the native test.

| Source | Speed | Sentence pause | Pitch | Exact WAV frames |
| --- | ---: | ---: | --- | ---: |
| Voice design | 1.00× | 180 ms | Natural | 110,045 |
| Voice remixing | 0.90× | 320 ms | Lower 3 | 123,716 |

The mixed-language script handoff also exported exactly 33,181 frames. The native suite passed 24 checks. Its three dubbing versions each preserved 202,450 frames and quiet ranges of 5,512, 8,820 and 105,430 frames. WAV and FLAC were sample-exact. MP3 and OGG decoded with correlations of 0.993061 and 0.994883. No new speaker identity or voice similarity is inferred from these results.

## Tiny Swara pitch · 24 December 2026

VJ-08.16 uses the existing graph input described by the [Tiny Swara model card](https://huggingface.co/Xeven7/tiny-swara). The original Bengali narrators offer relative steps from −3 to +3. The measured change depends on the speaker and script. An initial check expecting a fixed interval across the whole phrase failed for Swara F. A separate seven-step sweep for each narrator showed ordered changes with unchanged duration. The control therefore describes relative pitch. A regression test now checks a measurable shift in both directions and independently checks duration.

| Local test with one Bengali script | Lower 3 | Natural | Higher 3 | Frames per version |
| --- | ---: | ---: | ---: | ---: |
| Tiny Swara F, zero sentence gap | 250.6 Hz | 290.1 Hz | 324.3 Hz | 106,076 |
| Tiny Swara M, zero sentence gap | 132.0 Hz | 154.2 Hz | 182.2 Hz | 87,966 |
| Windows player WAV, F, 180 ms gap | 250.6 Hz | 290.1 Hz | 319.6 Hz | 110,045 |

The measurements estimate median fundamental frequency from autocorrelation peaks in 50 ms windows with 10 ms hops. They do not certify naturalness or dialect fidelity. The native preview checked six assertions including interruption, retry of just the Bengali passage and restoration of the pitch setting. The developer build opened the sample library in another process with the slider at +3 and reopened both saved productions.

Separate local suites passed all 14 selected checks across three invocations, including an opt-in MMS caption test and a long bilingual retry. A controlled write failure after 16,363,032 bytes at 85% left the earlier take untouched. Retrying produced 9,520,379 frames (431.76 seconds) in 19.09 seconds on this machine. These measurements are specific to this run.

## Numbered section exports · 24 December 2026

A combined isolated library with two books and two episode entries exposed both native actions. Cancelling the Windows folder picker left the selected book intact. Reopening the picker and choosing a folder saved three chapter WAVs. The same process switched to the episode and saved three turn WAVs. Numbering distinguished both Host turns. The Bengali guest filename remained intact. The concatenated 22,050 Hz samples matched the corresponding reordered book (276,413 frames) and repaired episode (185,457 frames) exactly.

A second run checked the final listening and lock safeguards. Ten book and sixteen dialogue assertions passed. The first chapter was verified before locking. A substituted guest could neither play nor be locked. A damaged locked turn could be unlocked, regenerated and exported without replacing the other turns. The independent decoder verified 280,509 frames in the book (110,045 + 74,591 + 95,873) and 186,481 in the episode (105,534 + 54,067 + 26,880). Isolated tests covered changes to the order or project, a late folder conflict, mismatched audio and cancellation after the first file.

## Completed productions across process restarts · 24 December 2026

Separate Windows previews reopened copies of synthetic libraries after the rendering processes exited. The saved book action disappeared in the empty second book and returned in the original. Both previews used the normal player and Windows Save As. An independent libsndfile decode confirmed mono 22,050 Hz samples in the chosen order.

| Selection | Saved format | Samples identical to the assembled PCM |
| --- | --- | ---: |
| Three reordered chapters after switching books | FLAC | 279,741 |
| Recovered episode with three turns | WAV | 184,689 |

After consolidating the open checks into one cancellable scan, a fresh local inference run matched all 279,485 samples in both book orders and 188,529 samples in each of three episode versions. A substituted whole book was rejected while its previously selected chapter remained exportable. Restoring the file allowed selection again. Different local generations can have different durations. Each comparison used its own source takes.

Signal checks reject a silent mix and flag near-full samples, pauses of at least three seconds or RMS below 0.01. The flags are advisory. These tests do not measure narration accuracy, long-form listening comfort or publication loudness.

## Book switch and interrupted section commits · 24 December 2026

VJ-20.06/07/11/13/15/18/21/22. The isolated book check interrupted rendering after committing the first chapter, before player startup. A separate SQLite context recovered its recording. Switching to an empty book and back retained the locked opening. Only the remaining English and mixed chapters generated new speech. The original order produced 110,045 + 93,825 + 73,567 frames. Reordering the last two chapters reused all three clips. Both 277,437-frame WAV files matched the corresponding sample sequences exactly. The separate episode run after the same transaction change produced three exact assemblies of 107,070 + 54,067 + 25,600 frames each. Compare individual takes within a run. Repeated inference may produce different lengths.

A forced SQLite failure rolled back the recording, settings, digest and chapter change for both production types. A late result for an edited script stayed in Asset library without overwriting the edit. Use the book or dialogue review mode and scripts/verify_speech_audio.py on the corresponding isolated preview.


## Recovery after a local recording changes · 24 December 2026

VJ-08.12. The original-model paragraph transaction now includes the digest of the decoded samples before opening the player. A four-paragraph native test interrupted the request after the third take. The first was intact. The second was truncated to four bytes. A different valid WAV was substituted for the third. The next batch reused the first recording, made replacement takes for two and three and generated the final paragraph. The original paths were untouched by recovery. The isolated test restored the damaged fixtures afterwards. The review passed 21 assertions. Storage tests checked cancellation, rollback, a missing legacy digest, project adoption and the links on the resumed project. A missing digest is insufficient for reuse.

VJ-08.10/32. Three new episode exports each matched their expected concatenated speech samples exactly. The host, guest and closing lines contained 107,582, 54,067 and 26,880 frames. A substituted guest file blocked assembly while locked, with no extra takes. Unlocking and reassembling regenerated only the guest, yielding 188,529 frames. A damaged reference output requires a separate deliberate render with confirmed permission. The native episode suite passed 11 assertions. A separate mixed dubbing run passed 22 assertions, including mismatched file rejection. Its three 202,450-frame dubs retained all silent spans. No voice similarity or long-form listening score is inferred.


## Native file picker and noise profiling · 24 December 2026

VJ-08.37–40. The isolated interactive Windows preview generated a three-line Bengali reading, then used the application Export window and native Save As for each format. All four files decoded to 113,779 frames at 22,050 Hz in an independent decoder. WAV and FLAC were identical to the selected source. MP3 and OGG correlations were 0.995427 and 0.996623 respectively. The first WAV used the suggested filename. It was identified by creation time and exact samples and moved to the isolated test output. Separate locked-file and pre-commit cancellation tests preserved existing destinations in all formats and removed staging files. Windows returned an access error for the locked target. The player now gives a specific recovery message. The verified scope is local export from mono 22,050 Hz playback with these encoders. It does not establish universal player compatibility.

VJ-11.05. The noise review adds a repeatable test perturbation to synthetic Swara speech with a one-second pad at each end. The application used the first 0.8 seconds as the noise profile and Balanced reduction. Mean square error relative to the clean source fell by 9.515 dB in the last half second, which was excluded from the profile. Error over the speech interval fell by 5.424 dB. The exported FLAC and removed-sound WAV summed to the exact input across 152,028 frames. Run the isolated noise mode and verify_speech_audio.py noise on that preview directory to check the exports. Isolated tests cover all three strengths, incomplete last blocks, extreme values, exclusion of references, an empty profile, cancellation, source replacement and failed database commit. This local filter assumes steady noise. It does not identify a speaker, isolate voices over music or establish a listening score.


## Comparing a source cue to its matching dub · 24 December 2026

VJ-13.14. The original and the matching dub each started at the selected 0.25-second cue and stopped at frame 41,895 (1.90 seconds at 22,050 Hz). The muted native test observed both player selections, active playback and exact stop positions. Bounds are now enforced at the audio provider instead of a 150 ms UI refresh. An isolated reader test verified the returned bytes at 22,050 and 48,000 Hz and the first read after releasing the limit. Changing the transcript, switching the narrator or language track, and substituting an unrelated WAV all blocked stale comparison. No hardware listening score was collected.


## Restart, cue timing and export integrity · 24 December 2026

VJ-08.31. Main 73497f5 reopened the three-line Bengali script after an injected rejection but lost the retry. New isolated Windows processes restored the selected middle sentence with the caret moved. Two projects containing identical text retained separate ownership. The native Retry passage action created one recording with 57,624 frames at 22,050 Hz. The next restart showed no retry. Project deletion, malformed metadata, profile exclusion, an edited draft, a changed voice and the successful database commit have isolated coverage. The worker WAV handoff precedes that transaction.

VJ-08.25–27 and VJ-12.02/08/15. Clock cases include ১০:৩০টায় and রাত ০০:০৫ মিনিটে. The actual Swara reading retained the original clock text. A repeated synthetic river sentence with two seconds of silence following each copy produced the same correct Bengali text twice in explicit Zipformer mode. The intervals were 0.00–2.18 and 3.76–6.14 seconds. The detector looks for at least 800 ms of near-silence within each chunk and preserves about 200 ms of context. This is a phrase heuristic. Ambient noise, fluent speech and pronunciation need listening tests.

VJ-13.11/17/22. A mixed Swara and Piper dub, its one-line revision and recovery from a substituted WAV each contained 202,450 frames. Each retained 5,512 silent frames before speech, 8,820 between cues and 105,430 after the last cue. The first cue was sample-identical in all three outputs. Reassembly after an explicit line render synthesized no additional speech. Substituting another valid WAV invalidated just one line. Reference voices never enter this reuse path. Below-millisecond overlap and extra samples from time compression have separate tests.

VJ-08.10/32. Both three-turn episode exports matched the concatenated recordings exactly. Turn lengths were 106,046, 54,067 and 26,880 frames, respectively. Only the guest was regenerated. VJ-28.06 delivery controls passed a separate native handoff and export of 34,717 frames with speed 1.15, pause 240 ms and a Bengali word pronounced in English via the dictionary. Identity remixing and text-conditioned voice creation remain open.

VJ-08.37–40. All formats decoded to the exact source frame count. WAV and FLAC matched the selected PCM. The following Pearson correlations compare decoded lossy output to the selected signal. They measure alignment and waveform agreement. They do not score perception.

| Selection | Frames | MP3 | OGG |
| --- | ---: | ---: | ---: |
| Bengali passage | 47,981 | 0.996503 | 0.998079 |
| Revised dub | 202,450 | 0.992638 | 0.993985 |

The native mismatch test preserved all four existing destinations. Isolated tests also rejected truncated encodings. To reproduce, use separate fresh UI review profiles with the approved Swara and Piper packs and VJ_MEDIA_CHECK set to spoken, dialogue or bengali. Close the preview after its success marker. Run scripts/verify_speech_audio.py with the matching mode and the preview executable directory. This reads only the isolated preview database and synthetic exports. No audio is published.

The initial opt-in suite used a folder missing MMS. Four tests failed. All four and the full engine test passed with the authorized qualification folder containing MMS. Independent Swara and Bengali model checks passed seven tests. The existing Starlette test client deprecation warning remains.


## Atomic paragraph progress · 24 December 2026

VJ-08.12. A test interruption immediately before player startup left a saved take without its paragraph checkpoint. The original-voice batch now saves the take, settings, optional project attachment and progress together. A new database reader saw the checkpoint before playback. Retrying produced exactly two takes for a two-line request, with no duplicate of the completed line.

Two temporary SQLite libraries exercised unnamed and named projects. A forced write failure rolled back the new take and its settings while retaining the previous checkpoint and project selection. A subsequent draft save did not repeat failed writes. A successful retry attached the final take and cleared progress. This does not simulate power loss between a worker finishing its WAV and the application receiving that result.

The same Windows build passed 19 paragraph and player checks, 48 speech checks and nine dialogue checks. The selected sentence contained 47,981 mono frames at 22,050 Hz. WAV and FLAC samples matched exactly. MP3 and OGG correlations were 0.996243 and 0.998156. Both episode outputs matched their respective sequences of 187,249 frames. Physical listening and Bengali IME interaction remain open.

## Late interruption in long narration · 24 December 2026

VJ-08.09. With VJ_MODELS pointing at the approved local Tiny Swara and Piper packs, set VJ_LONG_RETRY to 1 to opt into test_late_failure_preserves_previous_take_and_retries in ai-engine/test_bilingual.py. It runs the worker in a temporary library. The progress callback raises a synthetic write error at 85 percent. The model, partial audio and retry are real. This test does not exhaust the drive or interrupt the operating system.

A 4,574-character mixed text reached 16,364,568 staged bytes before interruption. The worker removed the partial file and kept the preceding WAV byte-identical. A new job synthesized the full input in 19.750 seconds. Blockwise decoding measured 9,518,843 mono frames at 22,050 Hz (431.694 seconds), RMS 0.111973 and no samples at the integer rails. Peak worker process RSS sampled at progress callbacks was 293,101,568 bytes. A separate exploratory run measured 321,982,464 bytes. Neither measurement is a memory bound. Retry starts at the beginning of the long job. Paragraph batches have separate progress records.

## Navigation past missing recordings · 24 December 2026

VJ-08.33. Previous take previously stopped at an entry without a WAV. The player now searches in the requested direction for a stored speech recording that exists. An isolated Windows run inserted a missing entry between two generated recordings. Previous take and Next take reached the correct earlier and later recordings. With only missing entries ahead, Next take retained the playing context and reported that no recording was available in that direction.

The paragraphs and playback suite passed 17 assertions. Both the post-navigation WAV and the WAV retained after a failed selection matched all 41,160 samples of the selected speech take. The isolated database test excludes imported audio and references. Entries with identical creation timestamps and corrupt files that still exist are outside this navigation check.

## Retain playback across failed selection · 24 December 2026

VJ-08.36. Loading a four-byte truncated RIFF previously dropped the current recording before the decoder failed. The player now prepares a replacement first. The invalid file left the previous reader and selection intact. A WAV export then matched all 41,160 source frames. Overlapping selections ended on the latest request. Closing the player invalidated a pending scan.

Three fresh isolated profiles of the same instrumented Windows build passed 48 Bengali speech checks, 13 paragraph and player checks, and nine dialogue checks. The last speech run measured 1,402 ms for the first Bengali command and 2,001 ms for the mixed command. All seven source scripts matched. Five WAV exports were exact. The 47,981-frame passage was sample-identical in WAV and FLAC. MP3 and OGG correlations were 0.996110 and 0.998202. The episode and revised episode each matched the source sequence of 181,617 frames. Encoder timing can vary between runs. Playback was muted.

For reproduction, use fresh isolated design review builds with VJ_PILOT_REVIEW set to 1. Run VJ_MEDIA_CHECK separately with bengali, paragraphs and dialogue. Use the two local speech packs only. The paragraphs test inserts unavailable sample metadata and invalid test audio in its own fresh profile. Keep private outputs out of source control.

## Missing voice samples · 24 December 2026

VJ-08.14. An absent latest Swara WAV previously stopped voice preview even with an older saved reading. The native paragraphs run appended two stale rows to a fresh test library without deleting audio. Swara preview selected and advanced the latest available reading. An unavailable English sample produced recovery guidance and left the Swara selection exportable. All nine native assertions passed, including the six paragraph checks.

A separate test verifies requested-voice matching, newest-first order and exclusion of reference and cloned audio. The search uses a background database reader and checks file existence. A present but damaged WAV still requires decoder validation. Playback was muted.

## Interrupted paragraph batch · 24 December 2026

VJ-08.12. A three-paragraph request cancelled while the second WAV was being written. Before the fix, rerunning it created four takes. After the fix a new database handle read the partial progress. The test navigated away and returned with the exact CR-separated draft, including a blank line. Retry reused the original first take and generated only the other two. All six native checks passed. Independent decoding gave 48,216, 1,268,583 and 41,160 frames respectively at 22,050 Hz, all non-silent.

A project retains one interrupted original-voice batch. Its checkpoint contains a request fingerprint and take IDs. It skips missing, mismatched and repeated IDs. A complete run clears the checkpoint. Unit tests cover damaged state, changed settings, changed input, missing files and ineligible references. A second run exercised full Windows process shutdown and launch. Using Windows UI Automation, the non-instrumented preview cancelled paragraph two after the first file was saved. After launch the same draft at 1.00x generated only two additional takes, with three complete outputs. In separate copies, omitting the finished file or setting the speed slider to 1.20x resulted in three new takes each. At 1.20x these had 39,984, 1,056,903 and 34,340 frames. The exact draft survived all three runs. All three cleared the checkpoint. Large-scale performance and abrupt termination between saving the recording and writing its checkpoint remain untested.

## Dialogue handoff and regeneration · 24 December 2026

VJ-08.10 and VJ-08.32. Import previously assigned Bengali-only Swara to a mixed-language line. The native review now creates an episode from a three-line speech draft, checks the saved turn text and narrator, and deliberately chooses the wrong narrator. Validation stops before any take is created. Choosing the local pair again saves the assignment. The fixture uses a mixed host line, a Bengali guest and an English host line. Existing production assignments are left alone.

With VJ_MEDIA_CHECK set to dialogue in a fresh instrumented preview, nine native checks passed. Regenerating just the guest retained the old recording and the other two IDs. Both exported episodes decoded to 188,017 mono frames at 22,050 Hz (8.527 s) in the final run. Each matched the concatenated samples of the respective three source takes. Another run produced 186,993 frames. The original speech draft and completed turns survived navigation.

ProductionTests covers locked rows, selection scope, pronunciation substitutions and refusal of an incompatible assignment. Mixed narration switches between two models. The fixture makes no claim about a single speaker maintaining character across languages.

## Selected passage exports · 24 December 2026

VJ-08.37 through VJ-08.40. A deliberately mismatched player analysis reproduced replacement of an existing test WAV with unintended audio. Matching-rate WAV exports now check the temporary file against the selected PCM hash before the existing selection, rights, cancellation and final move checks. A mismatch preserved the previous file. The isolated regression also confirmed cleanup and a successful overwrite with matching samples.

The native run passed 48 assertions. Independent decoding of seven local speech takes confirmed the original text, non-silent output and no samples at the integer rails. Five WAV exports matched their source recordings. The selected Bengali sentence was 47,981 mono samples at 22,050 Hz (2.176 s).

| File | Decoded samples | Sample identity | Correlation with source |
|---|---:|---|---:|
| WAV | 47,981 | Exact | 1.000000 |
| FLAC | 47,981 | Exact | 1.000000 |
| MP3 | 47,981 | Lossy | 0.996546 |
| OGG Vorbis | 47,981 | Lossy | 0.998225 |

These figures describe one input with the installed codecs. Other rates may require resampling. Only WAV at the matching rate has automatic staged comparison. The native test used the player export routine with private destinations and bypassed the interactive picker. Correlation does not measure listener preference.

## Retry a selection · 24 December 2026

VJ-08.31 previously lost the scope of a failed selection when the caret moved. Only full generation remained directly available. An isolated native test injected a rejected request for the middle sentence of a three-line Bengali draft. It then collapsed the selection. The recovery action reused only that sentence, with the current Tiny Swara M voice. The full draft remained unchanged in the editor and database. The result was a distinct take of 47,981 mono frames at 22,050 Hz (2.176 s). Independent decoding confirmed the export matched that take. A second injected failure followed by an edit cleared the retry.

The complete pass recorded 44 native assertions, seven scripts and five exact WAV comparisons. A synthetic rejection tests the recovery UI. The following synthesis used the real local worker. Existing recordings were untouched. No timing alignment or replacement inside an existing WAV is implied.

## Comparing two readings · 24 December 2026

VJ-08.34 previously allowed Play B for an entry whose file was absent. Invoking it cleared the selected A and disabled export. A disposable library with one stale row reproduced this through Windows UI Automation. After the fix the same row disabled Play B and switching. Export selected remained available for A. History flags missing audio. The shared player rejects an absent source before releasing the active take.

In a fresh preview the same calendar announcement produced 204,125 mono frames with Tiny Swara F and 183,427 with Tiny Swara M at 22,050 Hz. Command to selection took 340 and 357 ms. Play B and Switch takes advanced the muted player with the expected IDs. Prefer selected saved the M take. The missing-file path preserved that choice. The exported audio matched M sample for sample and differed from F.

The run passed 36 native assertions. Independent decoding checked six source scripts, four WAV exports, nonzero RMS, no samples at the integer rails and no leftover partial output. The compact dark comparison dialog measured 445 by 598 logical pixels at 100% scale. Larger text, physical audio and listener preference remain untested.

## Sentence boundaries · 24 December 2026

The same mixed sentence previously had five 3,969-frame silences, including 180 ms at the end. The two-sentence calendar announcement had two. The worker now keeps a stable sentence start across languages and model windows. It inserts the requested gap only when the next sentence produces audio. It recognizes CR, LF and CRLF. Existing recordings and source conversion remain unchanged.

The new mixed export had no exact-zero stretch above 150 ms. The announcement had one 3,969-frame stretch. Neither ended in padding. Separately, ten sentences produced nine gaps at 180 ms. Two sentences at 350 ms and zero produced one and zero respectively. These checks measure added digital silence. Perceived rhythm needs listener assessment.

| Windows check | Command to selection | Mono frames at 22,050 Hz | Seconds | RMS |
|---|---:|---:|---:|---:|
| Bengali meeting | 1,122 ms | 105,135 | 4.768 | 0.089701 |
| Bengali and English update | 1,930 ms | 107,326 | 4.867 | 0.127256 |
| Retry after cancellation | 346 ms | 102,077 | 4.629 | 0.093619 |
| Two pronunciation rules | 337 ms | 75,970 | 3.445 | 0.101086 |
| Calendar, time and taka | 653 ms | 204,125 | 9.257 | 0.122720 |

Three exported WAV files matched every sample of their respective selections. All five takes retained the original script and had zero rail samples. The opt-in male client test and six Swara speed renders with Zipformer spot checks passed separately. Earlier observations below used the old pause behavior.

## Spoken dates, amounts and abbreviations · 24 December 2026

Speech preparation interprets valid four-digit ISO calendar years, slash dates when the day exceeds twelve, hours and minutes, common units and a taka prefix with optional space. The source can use Bengali or ASCII digits. Impossible dates, ambiguous slash dates, hash-prefixed identifiers and invalid clock times keep a digit fallback. The front end leaves other locales, contextual abbreviation resolution, exchange rates and arbitrary ranges outside this scope.

The ordinary Swara review used a December 2026 announcement with a 10:30 time and a 1,250.50 taka amount. It retained the entire original draft and take, selected the result in 333 ms and exported 208,094 matching mono frames at 22,050 Hz. Duration was 9.437 s, RMS 0.114346 and peak 0.91739. A separate non-review preview began with no packs, blocked generation and retained an original mixed script and Bengali title. After the authorized packs were staged offline, two restarts verified recovery, generation, full-page history selection and return to the editor. Input came from Windows UI Automation. Physical IME use and listener accuracy remain untested.

## Pronunciation and history · 24 December 2026

The WinUI multiline control converted an injected CRLF into a single CR. The former LF-only parser read two rules as one. The reader now accepts CR, LF and CRLF. The native speech review entered two rules in the dialog and checked the transformed synthesis string, navigation, database history and original draft. Tiny Swara produced 79,939 mono frames at 22,050 Hz, RMS 0.097805 and zero rail samples. A second native history pass showed separate voice and date metadata for long titles and selected both earlier takes for exact WAV comparison. No private profile or personal recording was used.

## Windows mixed speech · 24 December 2026

The isolated b1dc19e preview generated 109,104 frames for the Bengali meeting announcement in about 2.65 seconds. With both Swara and Piper installed, a mixed Windows update still demanded MMS. The new ordinary bilingual route uses only the two hash-checked packs. It preserves the distinct consent-gated private route and the original Auto voice with MMS terms. The worker separates attached Latin and Bengali fragments before synthesis and keeps original offsets. A full-scale phrase now receives proportional headroom before PCM conversion. The initial 514-character render had ten samples at the PCM rails. The repeat had zero.

| Observation | Result |
|---|---|
| Create speech, first Bengali take | 1,088 ms to selection, 4.948 s, 109,104 frames, RMS 0.087206 |
| Mixed script with Windows 11 and a Bengali suffix | 1,700 ms to selection, 5.756 s, 126,915 frames, RMS 0.114315 |
| Bengali retry after cancellation | 358 ms to selection, 4.809 s, 106,046 frames, RMS 0.093371 |
| Separate CPU adapter check | 514 characters, 3.375 s elapsed for 52.628 s of audio. Process RSS after rendering was 296,349,696 bytes |

All three native takes decoded to mono 22,050 Hz with no full-scale samples. History switched back to both earlier takes and their WAV exports matched every PCM sample. An independent decoder compared the SQLite-selected originals and exports. The native test blocks empty input and language mismatches, exercises a muted advancing player, cancels a running job, checks temporary file cleanup and retains the draft through a compact dark view and navigation. Captured UI working sets ranged from 244.0 to 273.4 MiB. The recent history dialog truncated descriptive labels on long titles during this pass. These are single-machine observations. Voices change across script boundaries. No hearing, naturalness, dialect or identity assessment is implied.

For isolated checks run pytest on ai-engine/test_bilingual.py. For its real render set VJ_BILINGUAL to 1 and VJ_MODELS to an authorized Swara and Piper folder. The native review requires a fresh isolated review build with VJ_PILOT_REVIEW set to 1 and VJ_MEDIA_CHECK set to bengali, with the two packs and without MMS. Keep all review output outside Git.

## Long narration on 2026-12-21

For a mixed 1,650,000-character string already in memory, tracemalloc recorded 13,200,428 bytes of additional peak Python allocation through the first phrase on 1115bd7 and 5,655 bytes after incremental segmentation. Smaller 16,500 and 165,000 character inputs also used 5,655 bytes in the new run. Input storage, native models and full render memory are excluded. The script is still supplied in one request and rendered to a local WAV. Progress comes from completed source words and may pause within an expanded number.

An opt-in authenticated job with 33,120 characters was cancelled after over 160,000 bytes had been written. It reached cancelled in 0.140 seconds without a temporary or final WAV. The following 432-character job completed in 7.657 seconds and yielded 38.253 seconds of audio. Sampled process RSS peaked at 437,915,648 and 496,996,352 bytes respectively. These are observations on one CPU host. The test uses Piper and noncommercial MMS. Run test_narration.py with the environment described below.

## Tiny Swara on CPU

Evaluated [Tiny Swara](https://huggingface.co/Xeven7/tiny-swara) and reviewed [Indic Tiny TTS Bengali](https://huggingface.co/sulabhkatiyar/indic-tiny-tts-bengali). Chose the former for this trial because its single INT8 graph fits a 9 MB pack and runs with the existing eSpeak and ONNX dependencies. The alternative uses three graphs and has not been compared on the same host. No quality ranking is established.

Two voices rendered three short Bengali scripts each. The prototype measured 0.046 to 0.078 s per render with the model loaded, excluding file I/O and startup. Zipformer reproduced the words on those six clips. In a separate job test the female voice generated 54,332, 43,277 and 32,928 samples at 0.8, 1.0 and 1.3 speed. The male voice generated 47,746, 38,338 and 29,400 samples. The 22,050 Hz WAV files were finite and below full scale. Both default-speed clips returned the expected river term. Removal preserved the other pack. A 2.857 s male WinUI render returned all words including the spoken value of 25. These short synthetic checks do not establish listener preference or speaker similarity.

The independent frontend prioritizes Bengali script. It does not use a downloaded Python frontend or code-mixed lexicon. Punctuation, unknown phones, borrowed words and accents can vary. Auto retains its previous noncommercial MMS route.

## Bengali number and abbreviation check

Three short, synthetic MMS clips were decoded by Zipformer on the same Windows host. The 4.66 s clip returned the word for 25. The 3.89 s title and distance clip returned the words for doctor and three kilometers. The 3.89 s temperature clip returned the words for 25.5, but split and altered the word for temperature. The test in ai-engine/test_bangla_text.py checks target phrases. No human intelligibility score is inferred.

## Bengali recognizer update on main

With explicit Bengali input and translation disabled, the application now selects SayedShaun’s Bangla Zipformer INT8. All three synthesized Bengali clips produced Bengali script. The first trial had 2 word edits against 34 reference words, the integrated repeat had 3 against 34. The first two sentences were exact after normalization. The third showed differences including a split suffix. In the repeat, transcription took 2.16 seconds including initialization, then 0.39 and 0.27 seconds. A longer synthetic clip tested the authenticated job, adjacent cue timing, script and unload. This is not human speech qualification. The opt-in test rejects missing Bengali characters or an edit ratio of 60% or more per Bengali fixture. That coarse regression gate is not an accuracy target.

Choose Bengali explicitly. Auto still uses Whisper and had 7 edits against 9 mixed words in the latest repeat. No Bengali translation improvement is claimed.

## Historical Whisper Tiny baseline

On 2026-12-20 a synthetic test generated seven short mono clips on the reference CPU and transcribed them locally with Whisper Tiny Q5. English used Piper, Bengali used MMS for noncommercial evaluation and the mixed script used Auto. No personal recordings were used.

| Input group | Clips | Reference words | Word edits | Observation |
|---|---:|---:|---:|---|
| English | 3 | 45 | 3 | One mismatch involved the number seven appearing as a digit |
| Bengali | 3 | 34 | 34 | Every transcript used Latin characters in place of Bengali script |
| Mixed | 1 | 9 | 4 | The English portion survived. The Bengali portion did not |

The table records the first run. A second fresh synthesis and transcription of the same sentences produced 1 edit against 45 English words, 38 against 34 Bengali words and 6 against 9 mixed words. All three Bengali transcripts again used Latin characters. Insertions can make the edit count exceed the number of reference words. Each edit is an insertion, deletion or substitution after lowercasing, normalizing Unicode to NFC and dropping punctuation. Spelled numbers, transliteration and alternate spellings count as differences. The results combine front-end normalization, synthesis, recognition and formatting. They do not estimate the quality of any component in isolation. The sample is too small to generalize. No listener evaluation was conducted.

**Bengali recognition is unreliable.** Review every cue against the original before exporting or dubbing. For important material use a verified transcript. The language selector is a decoding hint. It does not guarantee the output script.

## Alternatives tested

Three Bengali initial prompts on the same three scripts failed to restore consistent Bengali orthography. A separate trial with [Whisper Small Q5](https://huggingface.co/ggerganov/whisper.cpp/blob/5359861c739e955e79d9a303bcbc70fb988958b1/ggml-small-q5_1.bin) also emitted an incorrect script on the first Bengali clip. That trial was stopped early and is excluded from the table. No additional model was enabled in the application. Evaluate a Bengali-specific recognizer with documented weight terms and consented real speech before recommending this workflow.

## Repeat the measurement

Install the English and Bengali speech packs and both transcription packs. Follow [the developer guide](Development.md) and confirm eligibility under [the model terms](../THIRD_PARTY_NOTICES.md). From the repository root in PowerShell run the following only for permitted noncommercial evaluation.

```powershell
$env:VJ_MODELS = Join-Path $env:LOCALAPPDATA 'voiceJibon/models'
$env:VJ_ROUNDTRIP = '1'
.venv/Scripts/python -m pytest ai-engine/test_roundtrip.py -qs
```

The optional test writes a timestamped JSON report under artifacts. It checks that the audio is finite and audible in amplitude, cues are nonempty and timestamps are in range. Bengali cues must also meet the script and edit checks above. Inspect the text and word edits manually. Generated audio stays in pytest temporary storage. No recordings or transcripts are uploaded.
