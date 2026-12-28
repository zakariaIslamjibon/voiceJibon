# voiceJibon user guide

## Working across the desktop

Use the left navigation to switch tools. **Projects**, **Audio files** and **History** are also available from the workspace menu. At short widths, use the navigation button. **Ctrl + K** opens search. The bottom player and **Export** refer to the selected recording.

- **Home** opens the current draft, local voice samples and shortcuts for narration, voice selection, transcription and mixing. These shortcuts use the current workspace.
- **Voice Library** combines text search, language, availability, type and categories. Bengali and English include mixed voices. **For this script** checks script compatibility, without estimating a speaker's quality. **My voices** keeps linked references separate. **Create voice** opens the local creation tools and their consent checks.
- In **Text to Speech**, use **Choose voice** to search installed original voices, hear a sample and choose a narrator. Cancelling preserves the current choice. **Assign speakers** copies the script into a dialogue project after confirmation. The two mixed narrators use different Bengali voices and the same English voice.
- **History** beside the script filters the last 100 original project takes by title or text, voice and date. It shows up to 50 matches. Choose **Full history** for the larger library. When space permits, **Take A** and **Take B** show a saved comparison or two recent versions of the same text. Selecting a take changes the player and export source. Short recordings up to 16 MiB can show a measured waveform. Private previews are excluded.
- In **Music**, try a composition brief, write notes or import a track. **Library** searches local music by title. Sort the results and use the star to add or remove a track from **Saved**. These stars are shared with **Audio files**. Export a recording or open **Audio Studio** to arrange it. Composition briefs are session notes. This build has no generative music model or online marketplace.
- In **Speech to Text**, drop one audio file, record a clip or open **Browse recordings**. Filter by title and **With transcripts**. Switch between **Transcripts**, **Subtitles** and **Dubbing** on the same recording. Select a timed passage to edit it and seek within the loaded source.
- **Export text or captions** exports the complete track including cues hidden by search. SRT and VTT carry timing. TXT contains lines, and JSON keeps speaker labels. DOCX and HTML add timestamps for reading. PDF requires the local Microsoft Print to PDF queue, uses the Windows spooler and has a 250-page limit. Use Word or HTML if that queue is unavailable. Speaker names are optional except in JSON. Exports omit local voice references. Check words, names and permissions before sharing.

## Core Voice on Windows

If you have the local x64 edition, open `voiceJibonCore.exe` in its original folder. Keep the engine and voice samples beside it. This build uses a separate library in `%LOCALAPPDATA%\voiceJibonCore\voiceJibon`. Your existing desktop projects stay in their original library. The first start verifies and stages the bundled local packs. This edition does not include MMS.

1. In **Voice Library**, preview a voice. On an empty library, five starter voices have matching offline samples. A usable saved reading for that voice takes priority. To organize original voices, open **Categories**, select a voice, check one or more categories and choose **Save categories**. Use **Filter voices** to find them later.
2. Open **Text to speech** and enter your script. For Bengali with English phrases, choose **Mixed**, then **Tiny Swara F + Piper** or **Tiny Swara M + Piper**. Both use the same English speaker. Changing the Bengali speaker does not change the English voice.
3. Choose **Reading style** on a supported voice. Try **Conversation**, **Storytelling**, **Calm**, **Lively** or **News**. These adjust speed and sentence and paragraph pauses. Standalone original Tiny Swara voices also adjust pitch. Move the sliders for a custom reading. **Natural** returns to normal speed, linked 180 ms pauses and neutral pitch where available.
4. Choose **Generate speech**. Listen, try another style, then select the take you want in **History** and choose **Export**.

## Emphasize a phrase in an existing take

Open a full original reading in its project. In **Audio Studio**, choose **Audio cleanup**. Drag across the waveform or set **Start (s)** and **End (s)**, then use **Play selection**. Select at least 20 ms and leave some of the recording outside the range.

Choose **Subtle**, **Clear** or **Strong** under **Emphasis** and click **Emphasize selection**. The new take keeps the original script and timing. The boost is up to 2, 4 or 6 dB and reduces near peaks. Use **Undo** and **Redo** to compare, then export the selected take. The tool acts on the selected audio only. It does not infer word boundaries or edit private voices.

## Keep and compare readings

Start typing in Text to Speech. Generating the first take saves an unnamed project locally. Generate another version of the same script with an original voice, open **Compare takes**, choose A and B, and select **Save pair**. Resume the script to recover the selection. Previewing an existing narrator sample does not change the export target.

Choose **Export** in the player for WAV, FLAC, AIFF, Apple Lossless (M4A), MP3 at 128 kbps or OGG Vorbis at quality 6. Local exports use mono audio at 22,050 Hz. The compressed MP3 and OGG options can change the waveform.

If an original paragraph batch stops, reopen its project and choose **Script actions → Render paragraphs**. The progress bar includes previously completed paragraphs. Its percentage reflects paragraph count and progress on the current paragraph. The app checks saved recordings against the script and settings. A completed worker file with matching recovery information can resume without a second generation. Missing or mismatched audio needs a new render. Changing a pronunciation rule or pause can start a new batch. Personal references are excluded from this recovery path.

To keep a place in a long reading, select an original saved speech take and choose **Script actions → Listening bookmarks** or right-click its waveform. Playback pauses. Step back or forward ten seconds, enter a name and choose **Add bookmark**. Select a saved position to jump, rename or remove it. On smaller screens scroll to the name field. Each take stores up to 100 labels locally in the ordinary library. Avoid sensitive names. Removing the take removes its bookmarks. Export still writes the whole selected recording.

**Speaking speed** adjusts supported original voices. Reset to 1.00× for natural speed. Generate another take to hear the change. Existing recordings retain their audio.

In History, deleting an unlinked take removes its local recording and settings. Open project details and choose **Unlink** first if the take is linked to a project and you want to remove that link. Unlinking clears affected comparison and paragraph links in that project. It leaves other projects and the recording intact. A cancelled deletion keeps the original selection.

In **My voices**, choose **Withdraw permission** for a personal reference to disable further use on this PC. Cancel any running job first. Withdrawal preserves the file, previous renders and saved checkpoints. Review separately authorized dataset copies in Dataset manager. Use the separate deletion action to remove the stored reference when no project depends on it.

## Private voices and regional inventory

Use **My voices** or **Voice library** to search protected profiles by name, description, tags, engine or speech variety. **Edit voice** changes protected labels. Search filters reset when you leave. See [profile management](INSTANT_VOICE_CLONING.md).

In **Regional voices**, select a division, a district and optionally a speech variety. Expand **Regional dataset coverage** and choose **Check local datasets**. This reads local metadata on demand. It counts saved Bengali and mixed datasets with current model adaptation permission. Ready sets contribute distinct audio, duration and transcript counts. Copies of the same audio count once within a selection. Overlapping selections can share audio. Avoid adding district totals together.

The review count reflects the native-speaker review field on the dataset. Sets with missing audio or failing readiness checks are counted separately. Inventory uses stored checks and known missing media. Verify the actual recordings before any use. This view neither trains a model nor establishes regional pronunciation.

## Sentence and paragraph pauses

In **Text to speech**, expand **Advanced settings**. **Sentence pause** controls the silence added between sentences on the same line. **Match sentence pause** keeps the previous behavior. Clear it to choose a separate **Paragraph pause**. A new line takes precedence over punctuation. Blank lines do not stack gaps. Zero adds no silence. A voice can still pause within its own audio. The controls apply within one reading. **Render paragraphs** makes separate takes.

## Bengali word hints

Select a local recording, the original transcript and **Bengali**. In **Bengali word hints**, enter up to 24 individual words separated by spaces. Each word accepts up to 40 Bengali letters and marks. Avoid punctuation, phrases and numbers. Review the words and estimated timing after transcription. Hints may add a second decoding pass. Leaving the field empty uses ordinary recognition.

Successful transcription saves the list locally with that recording in the ordinary library. Clear the field and transcribe again to remove saved hints. The batch uses the same list for each new track and skips existing tracks. The list is excluded from caption exports. A recognized word may still appear in the transcript.

## Assign a voice to one speaker

In **AI dubbing**, enter an identical **Speaker label** on each matching cue. Select a confirmed **Voice reference** on one cue. **Apply voice to speaker** lists the number of other cues to change, including search results outside the current view. Only this language track changes. Cancel keeps the first selection. Undo reverses the group action. To remove the reference, select **Source model** and apply again. Render the track to create new audio. Use a single-language narrator for references.

## Select a voice for the current script

Open **Voice Library** and choose **Compatible with script** to filter by the text that will be spoken after pronunciation rules. Choose **Use in speech** to return to the editor with the original narrator and its language. The original draft and existing recordings stay in the project. If the script contains a different language, edit it or select a compatible narrator before generating. **Review packs** opens model setup without changing the active recording.

Selecting another narrator affects the next reading. The player continues to show the selected take until you choose or generate another. In a wide editor, **Earlier take selected** indicates that the recording uses a different script or voice. Confirm the player label before exporting.

## Read Bengali scripts

In **Text to speech**, select a Bengali or mixed narrator. A sentence pause can follow a Bengali full stop even without a space or after a closing quotation mark. A line break uses the paragraph pause instead. Set the relevant pause to zero to omit added silence. The voice can still pause naturally.

A Bengali timetable such as ১৪:৩০টায় is read as দুপুর দুইটা ত্রিশ মিনিটে. For hours 13 through 23, inferred periods start at 13, 15, 18 and 20. An explicit Bengali period takes precedence. Times from 1 through 12 receive no inferred period. For temperatures use an explicit scale such as ৩২°C or ৯৮.৬ °F. A temperature in a Bengali script works with either Tiny Swara voice without an English pack. Other English words still require a compatible voice. Check specialized units by ear. A bare degree sign does not imply a temperature.

For a Bengali name such as মো. করিম, keep the abbreviation and name on the same line with a space between them. The reading expands the prefix to মোহাম্মদ without inserting a sentence pause. A line break still starts a new paragraph. Exact hundreds in numbers use the longer spoken ending, for example ১০০ জন becomes একশো জন. Labeled short codes keep their individual digits.

In a mixed reading, the Bengali voice reads a number and its supported Bengali unit together, even after an English label such as Weight. Bengali measurements can have a space between the number and the unit or use a joined form. Short forms for kilograms, kilometres, kilometres per hour, centimetres, millimetres and millilitres expand in the spoken text. A period on a recognized short form can stay inside the same sentence. The displayed script keeps the typed form.

In a mixed sentence, an explicit Bengali unit keeps the grouped number with the unit. For example, in Weight 1,250 কেজি only Weight needs the English voice. Both 100,000 and 1,00,000 work. A bare order number, a malformed group or a number on a different line does not acquire the unit's voice.

With Bengali narration, type kg, km, km/h, cm, mm, ml or mL directly after a number or separated by a space. The reader expands them in Bengali. English phrases such as Weight 15 kg stay in English in Mixed mode. Use a Bengali ending to read the quantity in Bengali, as in 5 kg-এর or 10 km-এ. These two endings work with the listed symbols except km/h.

Full Bengali unit names can take a case ending, as in 1,200 মিটারের. After a number, কেজি, কিমি, সেমি and মিমি also accept র and তে. A number followed directly by a recognized unit takes precedence over a code label. Use a comma or a new line to separate a real code from the next unit. Spell out ambiguous units such as m, unusual rates and other endings. Check the recording of any important quantity.

You can enclose the entire quantity in parentheses or matching single or double quotes, straight or curly. Keep the number and symbol on the same line. For example, আজ “৫ kg” চাল নিন stays in Bengali. Weight (5 kg) stays in English.

For a Bengali mobile number beginning with 01, use a single string or groups of 5–3–3 or 3–4–4 digits. After +880 use 4–3–3 or 2–4–4. Use spaces or hyphens. You may put +880 in parentheses or enclose the next two digits in parentheses before two groups of four. Keep the entire number on one line. Codes with an explicit Bengali code, PIN or OTP label support 3 to 8 digits or two equal groups of 2, 3 or 4. Mixed sentences also recognize English PIN, OTP, Code and Passcode labels. Check important digits before using a recording. The original script stays unchanged.

In Bengali text, ২৫% and ২৫ % both read as পঁচিশ শতাংশ. In a mixed script, use an explicit Bengali unit as in Offer 25 শতাংশ to keep the quantity with the Bengali voice.

In **Pronunciation**, turn on **Read Bengali word endings, PIN and OTP in Bengali** to keep terms such as office-এ, meeting-এর and file-টি in the Bengali voice. Uppercase PIN and OTP need a digit sequence and Bengali context. This project option is separate from common English words. Dictionary replacements run first. The option starts off and is unavailable with a personal reference. Check **Script after replacements** before saving. Switching the option off does not remove a take.

In a named **Text to speech** project, choose **Pronunciation → Use rules from → This project**. Enter one text=replacement rule per line. Check **Script after replacements** and choose **Save rules**. The script itself stays unchanged. Rules apply in order without regard to case. A project list takes the place of the shared dictionary. A blank project list reads the text as written. To remove the project list, select **Shared dictionary** and save.

For original voices, open **Pronunciation** in a named speech project and select **Use Bengali for common English words**. Review **Script after replacements** and save. This optional project setting runs after dictionary rules. It applies to a single lowercase word between Bengali words on one line. Supported words are office, meeting, file, phone, email, video, online, laptop, project, update, train, coffee, ticket, school, station, report, class, card and park. Capitalized words, adjacent English words and web addresses are left alone. For station-এ or ticket-এর use the separate word endings option. Clear the setting and save to return to the previous reading. Existing recordings stay unchanged.

For full English phrases choose **Mixed** and a **Tiny Swara + Piper** voice. The two speakers can sound different. Within one sentence the app reduces excess quiet padding and large level changes where the language switches. Use **Review voice packs** to open a missing pack. The original draft is kept.

To keep a short English phrase in the Bengali voice, choose **Phrase readings** in **Text to speech** with an original voice. The editor finds two to four lowercase English words between Bengali words on the same line after dictionary rules. For example, in “আজ coffee shop থেকে small cup নিয়ে আসুন।” try “কফি শপ” and “স্মল কাপ”. Review the spoken text, choose **Save readings** and generate a new take. Listen before exporting. The examples are optional spellings and may sound different across voices.

Leave a field blank to keep English. **Clear readings** followed by **Save readings** removes the overrides. **Cancel** discards edits. Each script keeps its own readings for up to 32 phrases with 64 characters each. This control preserves the draft and does not apply to personal profiles or standalone English sentences.

With an installed original mixed voice, use **Create pair** after a spelling changes the spoken preview. This saves the readings and creates two full recordings locally. A omits the phrase spellings. B uses them. Both use the same draft, dictionary, voice and timing settings. Use **Play A**, **Play B** or **Switch takes** to listen. B starts selected. Choose **Save pair** to remember this comparison in the project and replace any previously saved pair. The recordings remain in History even if you close the comparison. **Save readings** alone creates no audio.

Each project list supports 128 rules and 8,192 characters with a limit on text expansion. A script backup includes its project list. It leaves the shared dictionary on this PC.

Use **Asset library → Find duplicates** to group recordings that have identical mono samples and sample rates. Check **Used by** before managing independent copies. The scan keeps every recording and link. It clears current filters to show matches, then you can search within the results. **Show all audio** leaves the duplicate view. Scan again after changing files. A missing, changed or unsupported file counts as unavailable. Private paths, voice references, conversions and cloned speech are excluded. Saved book and episode masters remain linked even if you reorder sections.

In **Audiobooks** or **Podcasts**, use the menu next to **Duplicate** to back up a book or episode. Choose a private folder. A .vjb file can hold up to 500 original-voice sections, including unfinished ones. It saves their order, text, narrators, locks and current section. It includes the complete audio when a matching master is available. If the master is out of date, render it again first. The total limits are 2 GiB of PCM including the master and 4 MiB of project details.

In the same workspace choose **Restore book** or **Restore episode** from that menu. The app opens a separate copy. Use **Open saved book** or **Open saved episode** to select a restored master for export. Unfinished sections remain available for rendering. The backup file is unencrypted. Only open trusted backups.

In **Projects**, open a script's **More actions** menu and choose **Back up script**. Select a private folder. The new .vjb file contains the text, draft settings, linked original readings, passage revisions, saved comparison and selected take. This file is unencrypted. Keep it private. Open only your own trusted backups.

Use **Restore script** in **Projects** to choose a .vjb file. Open the new project with **Restored** in its title. This makes separate recordings and leaves the original project available. Local voice models are still needed for new speech. This backup excludes models, private voices, reference audio, captions and other projects. Each file supports 200 takes, 4 MiB of project details and 2 GiB of mono PCM.

In a named **Text to speech** project, generate the full script with an original voice. Select a shorter passage, keep the same narrator and choose **Render selection**. With that take selected, open **Audio Studio**, choose the full reading and press **Open full reading**. In **Replace a passage**, check the take. Set **Start** and **End** around the spoken passage and use **Play selection** to check your timing. The app shows any extra silence and rejects a take that is too long. Leave **Blend edges** on for a short transition or turn it off for an exact insert. **Replace passage** selects a new full-length version and keeps both originals in the project. Reopen the script to return to your last selection.

In **Audio Studio**, set a start and end time on a saved mono recording and choose **Crop selection**. From a transcript with **Word position**, preview the word first and choose **Save word clip**. Either action selects a new recording. Export saves the selected version. **Undo** and **Redo** switch versions during this session. The source keeps its captions. Check the cut by ear because word times are estimates.

In **Speech to text**, choose **Bengali** and transcribe with Bangla Zipformer. Select a **Word position** and choose **Play word**. The player uses the estimated start and stops at the next start or the cue end. The selector appears only when the model supplies a consistent set of times. **Split at cursor** uses the recognized time at a word boundary. Editing text or retiming the cue clears its earlier observations. Undo can restore them. **Timed JSON** includes available word starts in seconds. Importing captions does not attach model observations to a different recording.

In a saved speech project, open **Compare takes**. Select two original readings of the same text from that project and choose **Save pair**. The dialog remembers their order after you change projects or restart. **Play A**, **Play B** and **Switch takes** change which recording you hear and export. Saving the pair alone leaves the player unchanged. **Forget pair** keeps both recordings. Each named project can remember one pair. Other scripts can still be compared without saving a pair.

For **Voice pitch**, choose **Bengali** with an original Tiny Swara F or M voice in Text to speech. Choose up to three steps higher or lower, or reset to Natural. Steps are relative and can sound different across narrators. The draft remembers your setting. Selected passages and paragraph batches use it too. Reference, English, mixed and MMS voices keep their own delivery.

In Voice isolator, select an ordinary mono library recording. Drag across 0.25 to 15 seconds that contain just steady noise. Play selection to check the sample. Set Reduction and choose Reduce steady noise. The filter processes the whole recording into a new copy. Also save removed sound keeps the difference for review. It may still contain speech. Keep it private. Use a lighter setting if words sound dull. Music and other speakers cannot be isolated with this filter.

In AI dubbing, select the original or translated track. For mixed Bengali and English, install Tiny Swara and Piper and choose Source model for every cue. Choose Tiny Swara F + Piper in Narrator. Each language uses its own voice. Render line replaces just that line for the next mix. Render dub reuses matching original voices, fits lines to current cue times and saves another recording. The previous mix stays in the library. Changes to text, pronunciation, narrator, speed or pause can require new speech. Reference voices always render again. Check fast lines by ear and allow more time where needed. After rendering, select a cue and alternate Play original cue and Play dubbed cue. Each plays only the selected time range and selects the corresponding full recording for export. A changed transcript, another narrator or a new line requires a new mix before comparison.

In **Voice design**, choose an existing narrator and enter a preview script. **Generate reading** saves a take in Generation history and selects it in the player. Tone, character and delivery notes are for your reference. The app cannot create a new voice from a description.

In **Voice remixing**, choose an original narrator and adjust speed and sentence pause. Tiny Swara F and M also offer relative pitch. Use **Generate reading** to save a take without changing your current speech project. Use **Compare saved takes** to listen to different deliveries of the same script. **Open adjusted script** creates a separate project with the chosen settings. Pronunciation rules affect the audio. The editor keeps your original words.

Previous take and Next take skip missing recordings. If no recording is available in that direction, the player keeps the current selection. Asset library shows file recovery options.

If a selected recording cannot be opened, the current player and export remain available. Check the selected recording title before exporting. To recover a missing source, open Asset library.

Preview plays the latest available original reading for the chosen voice. If the most recent file is missing, the player identifies the earlier reading. With no available recording, check Asset library or generate a new take.

For separate recordings, use Render paragraphs in Script actions. Each nonempty line creates one take. If an original-voice batch stops, run Render paragraphs again with the same project, draft, narrator, speed, pause and pronunciation rules. Each saved take is checked against its original samples before reuse. Missing, damaged, substituted or unverified files are rendered as new takes. A partial batch follows an untitled draft into its own project. A completed batch clears its progress. Reference-based speech always renders again.

In **Podcasts**, open **Speaker assignment** and set **Pause after turn** on any unlocked turn with another turn after it. Choose 0 to 2,000 ms in 50 ms steps. Select **Render episode** to update the full recording. Timing changes reuse existing takes. The pause follows its turn when reordered and is ignored at the end. **Export turns** saves the individual recordings without added pauses. Episode backups include these settings.

If you cancel a replacement, the previous turn stays selected. If rendering finishes after switching projects, look for the unattached recording in **Asset library**. Reopen the original episode to try again.

Use Assign speakers in Podcasts from the script actions menu. Write each turn on its own line with a speaker name, a colon and a space. Newly imported mixed-language turns and chapters select Tiny Swara F + Piper. Install both packs and choose Source model. Bengali and English use distinct voices. Apply to this speaker checks the unlocked turns with the same name. Render turn makes a new take for this turn. Render episode checks completed audio and assembles the turns in order. A missing or changed original-voice recording is regenerated. Restore or unlock a damaged locked section first. Review a reference and render its affected section individually. Books use the same checks. A completed chapter or turn is linked to its project before playback starts. Return to that project after an interruption and render the full book or episode to continue from saved recordings.

Use **Open saved book** or **Open saved episode** to select the last complete recording for the current order. The control appears after assembly and returns after a restart. If a section changes, render the project again. The app checks the saved audio before replacing your player selection. Use **Export** in the player to save the complete recording. A level or pause warning is a prompt to listen. Intentional pauses can trigger it.

When all sections have recordings, choose **Export chapters** or **Export turns** and pick a parent folder. The new folder contains a numbered, mono 22,050 Hz WAV for every chapter or speaker turn in the current order. The app keeps Bengali names and replaces characters Windows cannot use. Select another parent folder if a previous export has the same name. Cancelling discards the unfinished files. Playback and locking also check the saved section. If its audio changed, restore the matching file or unlock and render that section again.

For a lossless copy, choose WAV, FLAC, AIFF (16-bit PCM) or M4A (Apple Lossless). The M4A option uses ALAC and requires a player with ALAC support. For a 22,050 Hz mono take, the player compares decoded samples with the selection before replacing a file. For MP3 and OGG it checks the selected source and the decoded frame count. Compression changes the samples. If verification fails, reselect the recording and retry.

Select text in the script editor and choose Generate selected text to make a separate take. If it fails, Retry passage uses the excerpt shown and the current voice, even after moving the caret. After reopening, resume the same script with the same original voice. Check the excerpt, then choose Retry passage or Dismiss. The app never starts a retry automatically. Editing the script clears it. A reference or private voice can only retry within the session. Generate speech still reads the full draft.

Use Compare takes to audition two readings of the same script. Include different scripts widens the list. Play A or Play B selects the recording. Switch takes carries the playback position over when it fits. Check the selected letter and duration before choosing Prefer selected or Export selected. If a file is unavailable, open Asset library to check recovery options.

Sentence pause adds silence between sentences and explicit line breaks. It skips language switches, model window boundaries and the end of a recording. Zero turns this added silence off. Engine timing can still vary.

For a script containing Bengali and English, install Tiny Swara and Piper in AI models if missing. In Text to speech, use Original voice, choose Mixed and select Tiny Swara F + Piper or Tiny Swara M + Piper. A shortcut also appears when a single-language voice cannot read a mixed draft. Each language uses a separate speaker. Generate, audition and use History to select the take to export. The optional Piper + MMS choice retains its separate noncommercial terms.

In Bengali passages, use YYYY-MM-DD for a calendar date and H:MM for a clock time. For an amount with up to two fractional digits, write ৳২৫.৫০, BDT ২৫.৫০ or 25.50 BDT. Leave a space next to the uppercase code. You can enclose the entire price in matching quotes or parentheses, for example “BDT ২৫.৫০” or (25.50 BDT). In an English sentence the code remains in English. Ambiguous slash dates remain sequences of digits. The original script remains editable.

In Bengali narration, write a range with an en dash and a single unit. For example, ৩–৫ km is read as তিন থেকে পাঁচ কিলোমিটার and ২৫–৩০ মিনিট as পঁচিশ থেকে ত্রিশ মিনিট. Use unsigned numbers. The reader also accepts decimal measures, quoted ranges and full Bengali units such as ঘণ্টা or মিটার. Use a regular hyphen for codes. English-only sentences keep their English reading.

Open Pronunciation and enter one text=replacement rule per line. The preview shows the first lines of the changed script before model-specific preparation. Rules apply in order, ignoring letter case, including matches inside longer words. The draft and history retain the original text. In History, the second line of a take shows its voice and local date and time.

On the current development branch, see [local media workflows](MEDIA_WORKFLOWS.md) for training, captions, speech conversion, dubbing, named productions and local settings.

See [Dataset manager and voice rights](DATASET_MANAGER.md) and [Instant Voice Cloning](INSTANT_VOICE_CLONING.md) for the V9 Windows feature branch. Review [local protection](VOICE_PRIVACY.md) before recording. No new installer or release was published.

## Install and launch
Use Windows 11 x64. Run the per-user MSI or extract the entire portable ZIP into a short local path and open voiceJibon.exe. Do not run from inside the archive. This preview is unsigned. Verify the file hash and origin before launching. The release is intended for evaluation. The desktop package includes .NET, Windows App SDK, CPython and FFmpeg. No system Python or account is needed. Allow roughly 1 GB for the unpacked app plus space for models and projects.

## First session

Use **All tools** to filter by task or area. Ctrl+K searches destinations, aliases and project titles. Select a result or press Enter for the first match. **Quickstarts** adds one of 17 prompts to a session brief. **Flows** plans compatible steps and supports zoom and undo. **Regional voices** separates division, district, locality and linguistic notes. These planning tools keep text only until the window closes. They cannot train regional models, generate media or execute workflows. Keep personal and consent records out of study notes.

Open **Caption review** from **Tools**, search or Quickstarts. Select local audio and choose a recognition language. Existing cues can be reviewed without reinstalling the recognizer. Filter, edit or jump to a cue in the player. The line indicator counts text elements. Timing changes and video rendering are unavailable.

For two Bengali voices with adjustable speed, download **Tiny Swara** (9 MB) in AI models. In Create speech choose Tiny Swara Bengali female or male. Open Speech settings to adjust speed. The pack works offline on CPU and uses Bengali script. Auto still switches between LJ Speech and MMS. Tiny Swara and MMS have different terms. See THIRD_PARTY_NOTICES.md before sharing.

1. Wait for **Local engine ready**. Open **AI models**. Choose **Download** next to LJ Speech (64 MB). The application verifies SHA-256 before loading and creates a short test clip after installation.
2. For Bengali MMS, confirm noncommercial use and install MMS (115 MB). Use **Auto** for text with English and Bengali words. Voices can change between languages. In Bengali passages the renderer expands integers up to nine digits, grouped thousands and lakhs, decimal fractions, percentages and selected titles and metric units. Prefix short codes with # for individual digits. Leading zeros, long identifiers and slash dates retain individual digits. Spell dates, times, ambiguous codes and names out for critical recordings. Your saved text is unchanged.
3. For Bengali captions install Bangla Zipformer (74 MB) in AI models. Open Tools with a recording, select Bengali as the source and leave Translate to English unchecked. This runs locally and needs no Whisper pack. Auto, English and translation use Whisper. The Bengali recognizer creates phrase cues, without punctuation guarantees. Review the model terms in THIRD_PARTY_NOTICES.md.
4. Add OpenVoice V2 (132 MB) for tone transfer and Whisper Tiny (33 MB) for recognition. These are independent downloads. After installation, speech processing runs locally. Offline users can copy the exact files named in [the catalog](https://github.com/zakariaIslamjibon/voiceJibon/blob/main/ai-engine/catalog.py) to the offline model folder and select **Refresh**. Renamed or altered files will fail verification.
5. Use **Settings** for hardware information, theme, pinned tool and pronunciation replacements. Enter one literal replacement per line, e.g. VJ=voice Jibon. The left waveform toggles the navigation rail. Ctrl+K searches tools and project titles.

## Narration
Open **Create speech**, enter “The ferry leaves at dawn.” and use Ctrl+Enter. Select a passage to render just that part. Expand **Speech settings** for English speed, pauses and paragraph batch generation. The last draft is saved locally. Choose Play, Pause, Stop or seek with the slider. Export WAV, MP3, FLAC, OGG, AIFF or M4A from the player. The internal signal is mono at 22,050 Hz. Projects lists local copies. Deleting a copy does not remove exports or the current draft.

## Personal voices
Obtain explicit permission before recording, cloning or training. Do not impersonate people or misrepresent synthetic audio. In **My voices** record or import a clear 8–25 second spoken sample. Confirm permission. Avoid music, silence and clipping. Save and open the reference, then render a new script. This is zero-shot tone transfer. The first 25 seconds condition OpenVoice. It may not match accent, pitch or identity. For speech-to-speech, open source audio in Studio and select the target reference.

**Multi-take training** adapts 22,816 decoder parameters from 3–12 authorized takes, with independent validation, resume and a previous-version backup. See the [training guide](Training.md) for data and permission requirements.

**Single-reference fine-tuning** appears when OpenVoice and a reference are available. It updates only 224 decoder parameters with a spectral reconstruction objective. Choose a reference, epoch count and learning rate. Each completed epoch saves one replacement checkpoint. Cancellation keeps the last completed epoch. Resume continues from those weights. Enable the checkpoint to compare it with zero-shot generation using the same sentence. Exported weights require the matching base model and reference. This is not a full professional speaker model. Validation loss does not measure speaker similarity.

## Edit and assemble
**Bengali captions need manual review.** Whisper Auto can produce Latin characters. Bangla Zipformer needs manual review for spelling, spaces and cue boundaries. Check the [evaluation](SPEECH_EVALUATION.md) and verify each cue against the original before export or dubbing.

* Import or drop a local file. Studio extracts audio from supported video containers. Set start, end, gain and fades. Adjust pitch and speed, choose an effect or a cleanup filter, then render a new copy. Use Undo or Redo during the current session. Choose a second clip to append or mix.
* Read the level summary in Studio before export. The scan reports overall RMS, maximum sample peak and samples above 99.5% of full scale. **Go to first peak** moves playback to the first sample over that threshold. **Go to longest pause** selects the start of the longest quiet passage. Each control appears only for a matching finding. Neither changes the trim range or the file. Quiet passages are continuous runs of at least 300 ms in approximately 50 ms windows with RMS at or below 0.005. Pauses can be intentional. Near-full samples alone do not prove distortion.
* Timeline stores one local arrangement. Add tracks from Projects. Set offsets in seconds, level, solo or mute. Lower levels before mixing to avoid clipping. Render the mix to create a project. Removing a source in Projects can make it unavailable to the arrangement.
* Audiobooks keeps separate named books on this PC. Add chapters or import TXT, DOCX or EPUB. Only readable document text is imported, with a 64 MiB expansion budget for archived documents. Assign each chapter a voice and language. After an interruption, reopen the book and choose **Render book**. The app checks saved chapters and continues with the missing work. If the recordings, order, book title and complete audio still match, it reopens the saved book. A damaged master can be rebuilt from intact chapters. Export through the player.
* Open a clip, then **Tools → Transcribe**. Set a language or choose automatic detection. Translation targets English. Search or edit subtitles and export JSON, TXT, SRT or VTT. Dubbing uses edited text, assigned profiles and estimated cue times. It can shorten long cues and introduce drift. It produces audio only. No lip sync or background separation is performed.

## Local GPU processing
Open Settings, select **Prefer GPU with CPU fallback** and click **Apply and refresh**. This restarts the engine when changing devices. Wait for the ready indicator. Run a narration task or train a voice, then reopen Settings to check the last ONNX session and training device. DirectML and CUDA are separate optional runtimes. GPU inference may be slower on short clips. Transcription, speaker embeddings and frozen training features use CPU. See docs/Acceleration.md in the source repository for setup. Switch back to CPU and apply if GPU work fails.

## Updates
Use Settings → Check GitHub releases for a manual check. Choose whether to include previews. This requests public release metadata only. Automatic installation is unavailable. Verify a new package and back up local data before installing.

## Privacy and recovery
Settings opens the data folder under %LOCALAPPDATA%\\voiceJibon. Close all copies before backing up or restoring the entire folder. Keep library.db, audio and models together. Back up the current folder separately before restoring a trusted copy. Voice files, drafts and transcripts are unencrypted. Avoid cloud-synced destinations for private exports. Uninstalling the MSI should leave this folder intact.

If a model fails verification, check space and connectivity, then retry. If the engine exits, use **AI models → Refresh**. Missing files after moving the executable usually require extracting the full package. Check microphone permissions and the selected Windows audio devices. Export diagnostics from Settings. Do not share recordings, databases or checkpoints in issue reports.

## Scope
Music and sound generation, image and video synthesis, avatars, visual automation, AI Producer, conversational agents and collaboration are development targets. No installed engine currently provides these workflows. See the feature matrix for precise gaps.
