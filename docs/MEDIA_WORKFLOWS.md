# Local media workflows

Open tools with Ctrl+K or All tools. Older shortcuts to Tools and Caption review still resolve. Sources come from the ordinary library. Private datasets and conditioned takes stay out of the picker. Importing media extracts audio into a local copy. Use only material you have permission to process.

## Speech to text

Import audio, record a clip or select saved audio. Choose **Original** and **Bengali** for Bangla Zipformer. Auto and English use Whisper Tiny. **English translation** creates a separate editable track. Whisper produced unrelated English for a Bengali sentence during testing. Verify translations manually. Replacing a saved track requires confirmation.

**Batch** accepts several saved clips. Existing tracks are skipped. A failure or cancellation stops the queue. Select the same files again to fill missing tracks.

## Subtitle editor

Search by text or speaker, choose a cue, edit its wording and times in seconds. **Play cue** pauses on a timer. The audible endpoint can overshoot due to buffering. **Split at cursor** estimates a boundary from text length. Adjust it by ear. Merge adjacent cues with matching assignments. **Adjust all cues** shifts times or replaces matching words on the current track. Speaker labels are manual. Voice assignments are separate.

Edits save locally after a short delay and on navigation. Undo and redo apply within the open editor. Import plain UTF-8 SRT, WebVTT or voiceJibon timed JSON up to 8 MiB. Styled WebVTT and cue settings are outside this importer. Imported files cannot assign local reference IDs. **Export captions** writes every cue in order, including hidden search results. Clear empty cues and interior blank lines and resolve invalid timing first. Overlap is permitted for text export and blocked for dubbing.

- SRT and WebVTT preserve multiple lines and millisecond timestamps. WebVTT escapes literal markup characters.
- Plain text follows cue order without timestamps. Speaker prefixes are optional.
- JSON retains timing, text and speaker labels. Local voice IDs are omitted.
- A temporary file is written beside the destination before replacement. Failure or cancellation preserves the existing destination.

## Voice changer and AI dubbing

**Voice changer** applies an authorized personal reference using OpenVoice V2. Confirm the intended use, render and compare the original and converted clips. A conversion becomes an ordinary library asset.

**AI dubbing** uses an original or English track. Choose a narrator and optionally a personal reference per cue. Render one line to a new item or generate the whole track. Full rendering resynthesizes all lines. Long lines are accelerated, remaining time padded and the end aligned to the original mono audio length. Check short segments for artifacts. The process saves individual takes and a combined audio item. Open **Video Studio** to replace the soundtrack with the selected dub.

## Video Studio

Choose a local MP4, MOV, MKV or WebM that starts at zero and has complete frame timings. **Extract audio** saves the source soundtrack to the ordinary library. You can then transcribe, correct cues and render in AI dubbing. Return to Video Studio, select the replacement recording, check permission and choose an output folder. A new filename is derived from the source name. Existing files are protected. Use a different folder for additional versions.

Under **Include subtitles**, choose an ordinary recording with saved text. This can be the original source of a dub. Select Original, English translation or both. Both options start off. Resolve overlaps on each track, remove markup and keep cue times within the picture. The first language is left unspecified. The separate English track is tagged as English. Video Studio writes plain selectable text without speaker labels or voice links. The player determines initial visibility. Temporary subtitle files contain plain text during processing.

The first non-cover video stream is copied. Additional streams and chapters are discarded. Audio starts at zero. The app measures presentation timestamps, trims longer audio and pads shorter clips to the picture duration. MP4 uses lossy AAC. MKV uses 16-bit PCM. Choose a compatible container. Jobs have a 30-minute timeout. No automatic lip sync, multitrack picture editing or embedded video player is included.

## Training

From **My voices**, open **Voice training**. Only confirmed personal references are eligible. Training requires explicit permission for every recording. Private dataset grants do not transfer here. The local OpenVoice path fine-tunes a limited decoder subset. Start with one epoch. See [training](Training.md) for the two modes. Checkpoint files and ordinary reference audio remain unencrypted. Sharing weights requires separate rights.

In **Training dashboard**, inspect a matching epoch report and held-out loss. **Compare speech** saves two ordinary local audio items from the test sentence using the reference alone and then the trained checkpoint. Confirm permission before creating this pair. The playback preference stays unchanged. The last pair remains a historical example after subsequent training. Loss cannot establish voice likeness.

## Audiobooks, Podcasts and Audio Studio

Use named productions. **New** starts empty. **Duplicate** shares existing take links until edited. **Rename** keeps the same project key. The original book and timeline retain their existing database keys.

- **Audiobooks** accepts a TXT, DOCX or EPUB as a chapter. Edit, reorder, assign voices and render sections independently. Full rendering reuses available takes and resumes with missing ones. Render before locking a section. Changing only its title preserves audio.
- **Podcasts** accepts a prepared script. Each nonempty line is a turn. A name followed by a colon and a space identifies a speaker. Select a narrator, then apply it to other unlocked turns with the same name. The app assembles the episode from rendered turns in order. Automated writing remains open.
- **Audio Studio** keeps original media when producing a new edit. Open **Timeline** for separate named mixes. Filter **Media type** by Asset library tags, choose a clip and select **Add track**. Set gain, offset, solo, mute and lock per track. Under **Range and fades**, set trim, length and independent fade durations. Zero length selects through the source end. Apply the range first. Enter a time from the start of this clip and choose **Split clip**. A cut snaps to the nearest sample, must leave at least 1 ms per side and must fall outside both fades. **Join next** combines consecutive parts of the same recording when their settings match and no fade crosses the cut. **Volume automation** applies a linear change in dB from the first to the last saved sample. Adjustments are added to the track gain. Stay between -60 and +12 dB. Trimming keeps the line at its source times. Apply again to fit the new range or use **Clear ramp**. Joining requires the same underlying line. Timeline undo is scoped to the open mix.
- **Include captions** on Timeline copies the saved original and English cues from audible clips into separate tracks on the rendered mix. Each cue is clipped to the used range and moved with the audio. A cue spanning adjacent split pieces stays together. Speaker labels follow the text. Voice assignments remain with the original. Sub-millisecond fragments that have no representable duration are omitted. Check overlap in Subtitle editor before dubbing. This setting starts off each time you open the timeline.
- **Previous mix** retains one prior track list for each mix after an edit. Choose **Recover as copy** to open the earlier tracks under a new name. The source mix stays untouched. Restore missing audio from Asset library first. The previous list protects its linked clips until the next edit or **Discard previous**. The copy lives in the same database and cannot restore the database or missing audio files.
- Select a finished item in the player to export it. Ordinary copies remain accessible outside the application.

## Sound effects

Open **Studio** and choose **Sound effects**. Choose a preset and set duration between 0.25 and 30 seconds. **New variation** chooses a number. Keep this number, the preset, duration and loop setting to reproduce the sound in the same runtime. **Create sound** saves a mono WAV and selects it for playback. Rain, wind and shore wash can blend the end into the beginning. This option does not repeat playback. Glass chime, rising sweep and low impact are one-shots.

Import authorized audio or use the Sound effects tag in Asset library. Search by name. **Reuse settings** selects the corresponding procedural recording and its controls. **Edit** opens Audio Studio. **Open in Timeline** selects the recording for **Add track**. Export uses the selected library file. **Sound brief** keeps temporary planning notes separate from the generator.

The public [sound effects overview](https://elevenlabs.io/docs/overview/capabilities/sound-effects) informed duration and variation checks. The local engine uses original oscillators, filtered noise and envelopes. It has no text-to-sound model.

## Local administration

**Workspace management** renames the local display and opens saved productions. It keeps the same data directory and Windows account. **Usage analytics** reads WAV headers and groups ordinary audio by type and creation date. Optional JSON export includes aggregate sizes, counts, seconds and unreadable files. Names, IDs, scripts and personal references are excluded. Memory and recent tasks are session snapshots. **Settings** includes hardware selection, privacy, dictionary and release channel preferences. **About voiceJibon** shows the assembly version and links to license information. Release checks are manual and never install packages.

## Public workflow references

The public [speech recognition guide](https://elevenlabs.io/docs/eleven-creative/playground/speech-to-text) informed language selection and editing. Vocabulary prompting is a new open requirement VJ-12.23. The [dubbing guide](https://elevenlabs.io/docs/eleven-creative/products/dubbing/dubbing-studio) informed fixed-duration checks. [Studio](https://elevenlabs.io/docs/eleven-creative/products/studio) and [audiobooks](https://elevenlabs.io/docs/eleven-creative/products/audiobooks) informed the project and chapter checks. See the [WebVTT specification](https://www.w3.org/TR/webvtt1/) for text track syntax. The implementation uses independent Windows controls and existing local engines.
