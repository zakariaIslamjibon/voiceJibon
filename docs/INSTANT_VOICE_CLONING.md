# Instant Voice Cloning

Phase 4C.2 · Signature V9 · Windows feature branch

Use speech you own or have explicit permission to store, synthesize and convert. The app applies the reference during generation. No weights are trained. The [Windows run](WINDOWS_VALIDATION.md) used two synthetic voices. A real person's likeness and pronunciation need listener review.

## Before you start

Open **Instant Voice Cloning** from Voices, My voices, Voice Lab, a compatible dataset, All tools or **Ctrl+K**. Install OpenVoice V2 and a compatible speech pack in the existing model manager. Bengali needs Tiny Swara, English needs the Piper English pack, and Mixed needs both. Read the [model and data terms](VOICE_MODEL_COMPARISON.md) before use. Installation may need a download. Inference works locally with installed packs and requires no account.

## Make a profile

1. **Create voice**. Enter a recognizable name and preview language. Expand the optional fields for a description, accent or speech variety and tags. A description cannot teach an accent. Choose an existing source or start private recordings. Fill in the [ownership record](DATASET_MANAGER.md) and confirm private storage. Select only the uses actually granted. A fresh form grants none by default.
2. **Add voice samples**. Import one or more authorized local files, drop supported audio or record through the Windows input device. If available, select a previously approved personal reference and confirm the new use. The private dataset retains a separate copy. Check each waveform, seek, play, pause, replace or remove a take. Replacing audio clears the current transcript. Older revisions remain in the dataset.
3. **Review sample quality**. Select one to six clear takes of the same speaker. Each must last 2 to 25 seconds. Trim long silences externally and import again. Re-record overloaded or very quiet speech. Listen for background music, a second speaker and incorrect words. The measured checks cannot identify a speaker or validate the transcript.
4. **Confirm voice permission**. Confirm this particular synthesis and conversion. If blocked, open the source record and check the purpose, date, storage confirmation and linked copies. A withdrawn grant stays withdrawn. The app does not turn on any additional purpose.
5. **Create and preview**. Choose a compatible source voice and type up to 500 characters or select an example. Generate locally. Switch between an original sample and the preview. Regenerate after edits. Cancel discards the pending result when the worker reaches a cancellation point. Choose **Save voice** only after listening. Keep the original dataset. A saved profile depends on its exact revision.

## Reuse and manage

In **My voices** or **Voice library**, find **Reference-conditioned voices**. Review its source, date, pack, language, permission status and storage. Play the saved preview or use the menu to favorite, edit the name, description, variety or tags, or delete after confirmation. Deleting the profile preserves the source and any external exports. General speech voices, personal references, trained models and regional entries are separate. The eight divisions and 64 districts are geographic metadata. Sylhet remains the initial research candidate.

**Search private voices** matches all typed words across names, descriptions, languages, engines, tags and speech variety labels. Combine **Favorites only** and **Filter by tag**. Use commas between tags. A tag can contain several words. **Clear filters** resets the current list. Search text stays in this view. **Edit voice** protects saved labels with the same Windows account. A variety label does not change pronunciation or confer permission.

Choose **Use in speech**, or select the voice profile in the editor. Enter a new script of up to 5,000 characters and generate. Mixed reads each language with its own source voice and applies the same approved references to both. The local engine shortens quiet padding at language changes within a sentence. Sentence and paragraph settings still control the separate pauses. Listen for changes in pronunciation or tone when switching languages.

A private take remains temporary. **Export the selected take before leaving the editor** if a copy is permitted. The app requires redistribution permission for an external copy, including a local destination. WAV, FLAC, AIFF and M4A (ALAC) preserve PCM in the tested path. MP3 and Ogg are lossy. Commercial rights and pack terms require separate review.

## If generation stops

- Missing model files require the corresponding installed, verified packs. Recheck the chosen language and model manager. A conversion failure rejects the take.
- A changed source needs a new review and preview. Expired or withdrawn access blocks future use. Restore a missing, matching original through Dataset manager before trying again.
- For a worker error, check available disk space and the local engine, switch to CPU, shorten the script and try again with current permission. Never re-import a restricted reference to bypass a block.
- A protected preview can become unreadable under another Windows account. See [privacy and recovery](VOICE_PRIVACY.md) and [open checks](KNOWN_LIMITATIONS.md).

Created by Zakaria Islam Jibon
