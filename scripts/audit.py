"""Rebuild the clean-room coverage ledger from public documentation metadata."""

import hashlib
import json
from collections import Counter
from datetime import date
from pathlib import Path

import design_index

base = "https://elevenlabs.io/docs/"
today = date.today().isoformat()
docs = Path("docs")
scope = json.loads((docs / "scope.json").read_text())
families = """Speech|overview/capabilities/text-to-speech|script|narration|Create speech|Piper, MMS, Tiny Swara|English and Bengali. No emotional conditioning. MMS noncommercial only.
Voices|overview/capabilities/voices|authorized sample|profile|My voices|OpenVoice V2|Reference timbre only, similarity needs listening tests
Training|eleven-creative/voices/voice-cloning/professional-voice-cloning|consented recording|checkpoint|My voices|OpenVoice V2|22,816 decoder parameters with held-out take or 224 single-reference weights. See Training.md
Audio processing|overview/capabilities/voice-changer|local recording|edited audio|Studio|FFmpeg, OpenVoice V2|Mono offline output
Recognition|overview/capabilities/speech-to-text|recording|timed transcript|Tools|Whisper Tiny, Zipformer|Segment accuracy varies, no speaker model
Dubbing|overview/capabilities/dubbing|media and corrected captions|timed speech|Tools|Whisper Tiny, Piper, MMS, Tiny Swara|English translation, audio export, drift possible
Music|overview/capabilities/music|brief and duration|music track|Create|Undecided|Need cleared music weights and memory benchmark
Effects|overview/capabilities/sound-effects|preset, variation, duration or authorized audio|sound clip|Sound effects|Local procedural synthesis and FFmpeg|Need licensed prompt-to-audio inference
Images|overview/capabilities/image-video|prompt or image|image asset|Create|Undecided|Need safe compatible image pipeline
Video|overview/capabilities/image-video|prompt or frames|video asset|Create|Undecided|Need video generation backend and memory profile
Avatars|overview/capabilities/image-video/avatars|authorized identity and speech|animated video|Create|Undecided|Need consent controls and verified animation model
Studio|eleven-creative/products/studio|local clips|rendered project|Timeline and Studio|NAudio, FFmpeg|Independent local mixes, mono audio only
Books and podcasts|eleven-creative/products/audiobooks|chapters|continuous narration|Audiobooks|Piper, MMS, Tiny Swara|Named books and scripted episodes. No automated scriptwriting.
Performance|overview/capabilities/voice-changer|performance recording|converted speech|Studio|OpenVoice V2|No explicit performance controller
Flows|eleven-creative/products/flows|typed graph|workflow results|Automation|Undecided|Need graph editor, execution isolation and caching
Producer|eleven-creative/overview|creative brief|project plan|Automation|Undecided|Local planning model and safe tools absent
Agents|eleven-agents/overview|agent definition|conversation|Automation|Undecided|No local conversational runtime or telephony
Library|overview/administration/assets|local files|saved asset|Projects|SQLite|Local audio entries only
Developer|api-reference/introduction|authenticated request|job or resource|Local API|FastAPI|Session token and loopback only
Workspace|overview/administration/workspaces/overview|workspace settings|policy or membership|Settings|Undecided|Single Windows account""".splitlines()
# IDs refer to stable ordered scope.json entries, independent of vendor endpoint counts.
partial = {
    8: [
        1,
        4,
        5,
        6,
        7,
        9,
        10,
        12,
        13,
        14,
        15,
        22,
        23,
        25,
        26,
        27,
        28,
        31,
        32,
        33,
        34,
        35,
        36,
        37,
        38,
        39,
        40,
    ],
    9: [1, 3, 4, 6, 8, 9, 10, 12, 14, 15, 16, 17, 18, 21, 22],
    10: [
        1,
        2,
        3,
        4,
        5,
        6,
        7,
        8,
        9,
        10,
        11,
        13,
        15,
        16,
        17,
        18,
        20,
        21,
        22,
        23,
        25,
        26,
        27,
        28,
        29,
        30,
        31,
        32,
        33,
        34,
        35,
        36,
        37,
        38,
    ],
    11: [1, 2, 4, 5, 9, 12, 13, 14, 15, 17, 18, 19, 20, 21, 23, 24, 25, 26, 27, 28],
    12: [1, 2, 3, 4, 5, 8, 10, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 23],
    13: [1, 2, 6, 7, 9, 10, 11, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23],
    14: [13, 14, 15],
    15: [2, 3, 4, 7, 9, 10, 11, 12],
    19: [
        1,
        2,
        3,
        5,
        6,
        7,
        9,
        10,
        11,
        12,
        13,
        14,
        15,
        17,
        19,
        20,
        21,
        22,
        23,
        24,
        25,
        27,
        28,
        29,
        30,
        32,
        33,
        35,
        36,
        37,
        38,
        39,
        40,
        41,
        42,
        43,
        44,
    ],
    20: [1, 2, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 18, 19, 20, 21, 22],
    21: [1, 2, 4],
    22: [1, 2, 3, 4, 5, 6, 7, 8, 10, 11, 18, 19, 20, 21, 32],
    25: [1, 2, 4, 5, 6, 7, 8, 9, 12, 13, 14, 15, 16, 17, 20, 22, 23, 24],
    27: [1, 7, 8, 9],
    26: [1, 2, 3, 4, 5, 7, 8, 10, 11, 12, 13, 15, 18],
}
verified = {
    "08.10": "Local multi-speaker episode with separate original voices, independent pauses, reassembly, restart and restored backup.",
    "08.32": "Regenerate a selected mixed turn without replacing adjacent takes. Checked cancellation, late work, project switch and reopened WAV.",
    "08.36": "Local PCM level, peak and quiet-window checks, seek controls, corrupt WAV refusal and preserved playback and export.",
    "08.33": "Local history, project protection, cancellation, deletion, restart recovery and selected export.",
    "09.14": "Protected voice search in two native workspaces with English and Bengali terms, combined filters and reset.",
    "09.15": "Protected favorites persist after reopening. Both private lists filter favorites and retain access restrictions.",
    "09.16": "Protected tag editing, tag dropdown, exact multiword tags, case matching and reset.",
    "09.21": "WinUI edits name, description, tags and variety with version checks. Protected preview and source permission preserved.",
    "08.04": "Native Bengali and English original narration. Tested both language directions, missing pack recovery, draft, recording selection, restart and exact WAV.",
    "08.13": "Voice Library and editor selection for mixed and Bengali original voices. Checked a missing pack, incompatible input, project changes, restart and exact selected exports.",
    "08.14": "Preview an intact saved original reading or a matching offline Core sample. Preserve the selected export.",
    "08.19": "Six editable reading styles. Mixed narration, reset, manual changes, take restoration and exact WAV export.",
    "08.29": "Emphasize a selected speech interval. Four real readings retained exact PCM outside the range and exported after restart.",
    "09.13": "Assign and filter multiple categories per original voice. Save, cancel and reopen the library.",
    "08.27": "Native dotted name titles and measurement abbreviations kept their source text, correct pause count and exact selected audio after relaunch.",
    "08.28": "Independent sentence and paragraph silence in original Bengali, English and mixed readings. Twelve exported WAVs matched the selected takes.",
    "13.06": "Manual exact speaker labels with confirmed references. Native group apply, undo, redo, source reset and a timed three-line synthetic dub.",
    "08.22": "Shared and project-specific rules, script preview, project switch, cold launch and independent backup round trip.",
    "08.23": "Local Bengali speech generated and transcribed with different pronunciations of the same script in two projects.",
    "25.21": "Native asset scan found 8 exact groups among 21 recordings. Independent PCM comparison agreed. All 21 WAVs remained unchanged.",
    "25.23": "Restored independent script, audiobook and episode copies. Verified selected edit, chapter order, locked section, turns and masters after restart.",
    "25.18": "Windows folder picker created a verified local script backup with original speech and a passage revision.",
    "25.19": "Windows file picker restored an independent script and three recordings. Selection reopened in a new process.",
    "08.31": "Original-voice selection, persistent retry, timed replacement and saved revision. See SPEECH_EVALUATION.md.",
    "19.18": "Sample-accurate crop from a recognized word range or an Audio Studio selection into a new recording.",
    "12.07": "Observed Bengali word starts with native navigation, splitting and local JSON export.",
    "20.20": "Numbered WAV files after chapter reordering. Windows folder picker and independent PCM checks.",
    "20.21": "Reordered book reopened after restart and book switch. Windows FLAC export matched all 279,741 samples.",
    "20.22": "Three-turn episode reopened after restart. Windows WAV export matched all 184,689 samples.",
    "08.41": "Lossless AIFF PCM and ALAC M4A. Native Windows picker and decoded WAV comparisons for both formats.",
    "08.34": "Local A/B switching, project-scoped comparison recovery, preference and exact selected WAV export.",
    "08.12": "Native original-voice batch with repeated lines, progress, cancellation, restart and changed project rules. Both selected exports matched.",
    "08.15": "Windows rate changes using Piper, Tiny Swara and mixed narration. Verified durations, take settings, project switch, reset and selected WAV.",
    "08.16": "Seven relative pitch levels on original Tiny Swara F and M. Real output measured separately from speed.",
    "08.37": "Selected 22,050 Hz mono WAV. Native Windows picker, exact PCM and destination protection.",
    "08.38": "Selected mono MP3. Native picker, full decode, source identity, frame count and correlation.",
    "08.39": "Selected mono FLAC. Native picker, staged PCM verification and independent decoder.",
    "08.40": "Selected mono OGG Vorbis. Native picker, full decode, source identity, frame count and correlation.",
    "13.14": "Alternating source and dub at identical local cue bounds. No simultaneous playback.",
    "13.17": "Original-model line replacement retained during local dub assembly and independent PCM verification.",
    "08.07": "Two-pack Tiny Swara and Piper narration, cancellation, retry, history and selected WAV. See SPEECH_EVALUATION.md.",
    "08.06": "Portable English text to waveform • docs/screenshots/speech-dark.jpg and test_real",
    "08.35": "Waveform of actual generated speech • docs/screenshots/speech-dark.jpg",
    "10.22": "Hardware.Detect, ONNX profile and CUDA training on GTX 1650. See Acceleration.md",
    "12.03": "Tools on English test clip • docs/screenshots/transcript.jpg and test_real",
    "12.18": "Local UTF-8 SubRip export from edited cues. Multiline Bengali, timing, cancellation, locked destination and Windows round trip. CaptionTests.cs.",
    "12.19": "Plain WebVTT export with escaped text, millisecond timing and native round trip. CaptionTests.cs. Styling excluded.",
    "12.20": "UTF-8 plain text in cue order, multiline Bengali and English, exact output assertion in CaptionTests.cs. No timing in text.",
    "12.21": "Timed JSON with speaker labels, local IDs excluded. CaptionTests.cs and native round trip. No external schema compatibility.",
    "15.06": "Local effects duration from 0.25 to 30 seconds rounded to the nearest 22,050 Hz sample. Six patches in ProductionTests.cs and native four-second WAV export.",
    "15.08": "Repeatable numbered variations in the current runtime. Six presets checked for identical same-seed and different alternate-seed PCM. No prompt interpretation.",
    "19.02": "Added local track and rendered a mix • docs/screenshots/timeline-light.jpg and MixWithOffset",
    "19.16": "Unlocked mono clip split at the nearest 22,050 Hz sample outside fades. Source, timing, gain and rendered PCM retained through undo, redo and reopen. ProductionTests.cs and Windows timeline run.",
    "19.23": "Independent linear fade-in on mono audio. All samples checked for four envelope cases including split and native range edits in ProductionTests.cs and WINDOWS_VALIDATION.md.",
    "19.24": "Independent linear fade-out on mono audio. Sample comparison through the final frame, split, join and separate Windows controls. ProductionTests.cs and WINDOWS_VALIDATION.md.",
    "26.04": "Authenticated local HTTP schema 0.2.1 matched docs/openapi.json. Native filter, schema refresh and saved JSON checked. Event streams documented separately.",
    "26.08": "test_security and verify_engine.py • HTTP bearer, session scoped",
    "26.12": "test_real • cancelled long speech, no completed file",
}
licenses = {
    "Piper": "GPL-3.0-or-later runtime, MIT voice repository, separate terms to review",
    "MMS": "CC BY-NC 4.0",
    "Tiny Swara": "Apache-2.0 model, CC BY 4.0 Rasa data",
    "OpenVoice": "MIT",
    "Whisper": "MIT",
    "Zipformer": "CC BY-SA 4.0, review base and dataset terms",
}
conditioning_paths = {
    "09.01": "OpenVoice V2 converted Tiny Swara, Piper and mixed speech with two synthetic references. Human speaker match and pronunciation review remain open.",
    "09.06": "Protected reference profile and preview reloaded after a cold restart. No training or identity validation.",
    "09.08": "Original and generated audio both advanced on the muted native device. No blind comparison or speaker-similarity rating.",
    "09.09": "A saved protected preview reopened on Windows. Withdrawal denied reuse. No perceptual assessment.",
    "09.10": "Measured near-full counts, duration and four Bengali machine readbacks. Listener review remains necessary.",
    "09.12": "Voice Library supports categories, availability, language, script and recent use. Linked profiles stay in My voices. No shared catalog.",
    "09.14": "Local protected profiles only. Separate search for standard voices.",
    "09.15": "Local profile favorites only. No synchronization.",
    "09.16": "User labels on protected profiles. No managed taxonomy.",
    "09.21": "Metadata only. Changing recordings or revising permission still requires a fresh preview.",
    "09.22": "Editable protected tags and variety labels, model and revision kept fixed. No external profile interchange.",
}
dataset_paths = {
    "10.01": "Private staging uses the existing capture device. Live microphone and interruption during capture remain untested.",
    "10.02": "Two private WAV copies imported together. Windows picker added another fixture on restart. Other formats and physical drop remain unqualified.",
    "10.07": "V8 five-step local save, Bengali draft restart and independent purposes. Permission is local attestation only. No training integration.",
    "10.08": "Local filtering, revisions and regional coverage by district, variety and current adaptation grant. Large collections and multi-device restore remain open.",
    "10.11": "Quiet proportion from 50 ms PCM windows. No speech detector or noise estimate.",
    "10.13": "Input and rendered-window checks plus near-full sample counts on private PCM. No intersample peak detection.",
    "10.15": "Batch rollback on matching normalized PCM in a dataset. No perceptual or cross-dataset speaker matching.",
    "10.16": "Private remove, replace and exact sample recovery with revision retention. No automatic noise removal.",
    "10.17": "Regional counts exclude missing, expired, withdrawn and ineligible datasets. Distinct audio and transcript counts are metadata checks only.",
}
production_paths = {
    "10.18": "Native training configuration selects personal references and requires a separate purpose confirmation. No transfer of dataset grants.",
    "10.25": "Local worker reports epoch progress. Final state observed in an isolated desktop run.",
    "10.26": "Current checkpoint held-out validation metrics and recent loss bars. No speaker similarity rating.",
    "10.28": "Export active epoch metrics as numeric CSV from Training dashboard. No raw worker logs or text-only legacy reports.",
    "10.29": "CPU single-reference and multi-take checkpoints with held-out metrics, rotation and cancellation. Legacy files can lack source binding.",
    "10.34": "Bengali reference and trained outputs on one script from the same conditioning profile. No listening scores.",
    "10.35": "Generated both comparison clips without changing the trained playback preference. No real speaker evaluation.",
    "11.01": "Converted a synthetic Bengali recording with an authorized synthetic reference. No identity score.",
    "11.02": "Separate Voice changer with explicit confirmation. Actual ONNX conversion through the desktop service. No live streaming.",
    "12.10": "Manual per-cue speaker labels and local assignment. Automatic diarization remains open.",
    "12.12": "Timed editor, bilingual multiline autosave, split, merge and undo. Keyboard focus tested. Narrator pending.",
    "12.13": "Local recording title and transcript presence filters. Cue and speaker search within one track. No cross-recording full text index.",
    "12.15": "Editable cue boundaries and global offset. No forced word alignment.",
    "12.16": "Local replacement and multiline corrections. No language model correction.",
    "12.17": "Two synthetic Bengali clips processed in sequence. Existing saved tracks are skipped. No asynchronous queue resume.",
    "12.23": "Optional Bengali word hints in Zipformer. Recognition and word timing can change. No English hints, phrases or translation bias.",
    "13.02": "Extract audio, render a timed dub and select it in Video Studio. Manual handoff. No automatic translation acceptance.",
    "13.23": "Selected Bengali dub and optional original and English text exported as MP4 and MKV. 130 synthetic frames unchanged. One tested source codec. No lip sync.",
    "19.03": "One source video stream with external audio replacement. No multi-clip video timeline.",
    "19.44": "Video Studio exported MP4 with AAC and mov_text and MKV with PCM and SubRip. Checked decoded words and times. Other inputs and hardware players unqualified.",
    "13.06": "Manual speaker labels only. No speaker inference or human likeness measurement.",
    "13.09": "Whisper Tiny returned unrelated English for one synthetic Bengali sentence. Preserve and check the original.",
    "13.11": "Two-cue Bengali and mixed dubs retained all 202,450 frames and silent regions. No perceptual sync score.",
    "13.14": "Original and matching dub replay the same sample range on demand. No simultaneous playback or perceptual sync score.",
    "13.17": "Full dubs reuse verified original-voice lines. Manual retakes survive assembly. Reference lines render again.",
    "13.21": "Original and English subtitle streams survived extraction from both local video containers. No additional translated audio versions.",
    "15.01": "Free-text synthesis needs a licensed local model. The sound brief stores notes in the session only.",
    "15.02": "Procedural rain, wind and surf. No acoustic realism evaluation.",
    "15.03": "Generated a rising sweep and impact from oscillators and filtered noise. No prompt conditioning.",
    "15.04": "Three local ambience presets with adjustable duration. No scene interpretation.",
    "15.07": "Optional overlap blend on three ambience presets. Sample boundary checks only. Listening and gapless player playback pending.",
    "15.09": "Local effects, import tags, name search and recall of synthesis settings. No remote catalog.",
    "15.10": "Opened selected effect for non-destructive Studio editing. No dedicated multichannel effects editor.",
    "15.11": "Native playback position advanced on a saved sound with output muted. No preview before saving.",
    "15.12": "Selected local WAV export matched procedural PCM. Other formats and full picker sequence remain open.",
    "19.01": "Named local mixes survive reopening independently. No video tracks.",
    "19.05": "Select music-tagged assets and mix at an offset with independent gain. Checked with a pitched chime. No tempo grid or stems.",
    "19.06": "Sound effects filter and named tracks. Verified a procedural effect mix and selected WAV export. No surround or bus effects.",
    "19.07": "Optional original and English tracks follow sample-aligned trim, split and offset. Voice IDs excluded. Two selectable text streams checked in both video formats. No visual subtitle lane.",
    "19.15": "Non-destructive offsets and trim lengths checked against PCM in ProductionTests.cs.",
    "19.17": "Join adjoining sections of the same take with matching settings. Verified identical PCM. Other sources require mix rendering.",
    "19.27": "Source-anchored linear adjustment across the saved clip. Exact PCM through split, undo, join and reopen. No multi-point editor.",
    "19.36": "Invoked Undo for split and join in the native Timeline. History stays within the active project.",
    "19.39": "One previous named mix stored with the current edit. Reopen and recover as a separate copy. No physical crash or full library recovery test.",
    "19.37": "Invoked Redo for split and join. History is session-only.",
    "19.22": "Lock protects timeline controls. No multi-user editing.",
    "20.06": "Independent named books and episodes. Chapter order and existing take links are preserved.",
    "20.10": "One narrator per script turn or chapter. No inline direction tags.",
    "20.11": "Lock a rendered chapter or turn. No lock on arbitrary text spans.",
    "20.13": "Rendered the missing chapter while retaining the first take ID. No sentence cache.",
    "20.18": "Piper English and Tiny Swara Bengali turns assembled as an episode. No automatic scriptwriting.",
    "20.19": "Import lines with speaker names from a script. No AI summary or dialogue generation.",
    "20.22": "Episode saved in the ordinary player. Dedicated podcast distribution and chapter metadata pending.",
    "27.01": "One local library with a custom name and switchable productions. No multi-user roles.",
    "27.07": "Aggregate time and storage from WAV headers. Excludes private references. No telemetry.",
    "27.08": "Current desktop working set and up to 50 recent session jobs. No historic sampling.",
    "27.09": "Local audio size by category and aggregate JSON. No billing data or GPU history.",
}
rows = []
for i, f in enumerate(families, 8):
    family, slug, source, result, place, models, limit = f.split("|")
    for n, name in enumerate(scope[str(i)], 1):
        ident = f"{i:02}.{n:02}"
        row_limit = {
            "08.05": "Tiny Swara F and M. Local timetable, temperature, dialogue and conversion tests. One initial word and some temperature units varied in machine transcripts. No listener rating or regional claim.",
            "08.33": "Local take search, date and voice filters, selected export, recovery and guarded deletion.",
            "08.37": "V5 Windows picker completed for two Bengali takes. Exact PCM in both cases. Other Windows environments untested.",
            "08.38": "V5 selected MP3 decoded to 68414 frames. Automated render only. No listening assessment.",
            "08.39": "V5 selected FLAC decoded to matching PCM. Native picker exercised with WAV only.",
            "08.40": "V5 selected OGG decoded to 68414 frames. Automated render only. No listening assessment.",
            "25.01": "V6 local audio list and grid. Private references are separate. No image or video library.",
            "25.02": "V7 mixed Bengali script and selected audio reopened after restart. Duplicate links protected shared media. See WINDOWS_VALIDATION.md.",
            "25.04": "Local title and script search. Bengali name lookup verified in V6.",
            "25.05": "Local type filters and sort. Imported audio filter exercised in V6.",
            "25.07": "Local audio categories. Music and effects are user classifications only.",
            "25.08": "Local project, tool and template stars. No synchronization.",
            "25.09": "V6 shared player, measured waveform and muted seek position. No listening score.",
            "25.12": "V6 duplicate project shares audio IDs. Removing a copy preserves the original file.",
            "25.14": "Title and local classification. Duration and size read from WAV.",
            "25.15": "Eleven original editable script starters. Bengali announcement applied through native UI. No project template marketplace.",
            "25.16": "V7 imported a long Bengali and English WAV name. Other media formats not requalified.",
            "25.17": "V6 selected audio export matched 210342 PCM frames through Windows Save As.",
            "25.22": "Local generation history, Bengali search, clock, speed and selection. No shared library.",
            "25.23": "V7 restored a matching WAV via the Windows picker. Shared and generated audio need a saved sample match. No reconstruction or private reference relink.",
            "25.24": "V6 Home reopens scripts and standalone audio from the local library.",
            "08.09": "Long bilingual generation and named listening positions on original speech. Full book qualification pending.",
            "08.15": "Piper, Tiny Swara and mixed narration. No rate control for MMS or Auto.",
            "08.25": "Dates, clock periods, temperatures, selected metric symbols and regular endings on full and short Bengali units. Other forms remain ambiguous.",
            "08.26": "Grouped measures, decimals, spaced percentages, taka, poisha, domestic and international mobile layouts and explicit code labels. Ambiguous groups and label recognition remain limited.",
            "08.27": "Bengali titles, number marker, joined and separated metric units, punctuation and English Dr. No context disambiguation.",
            "08.36": "Studio scans mono PCM for RMS, sample peaks and quiet runs. Tested both seek controls on a synthetic Bengali fixture. No true-peak or perceptual score.",
            "09.03": "Multi-take decoder adaptation and held-out audio diagnostics. No human voice similarity score. See Training.md.",
            **dataset_paths,
            **conditioning_paths,
            "10.23": "NVIDIA free VRAM snapshot on refresh and CUDA allocation checks. No continuous chart.",
            "10.33": "Per-epoch held-out loss, peak and quiet windows verified on synthetic CPU and CUDA runs. Listener evaluation outstanding.",
            "10.30": "Resume at completed epochs, same PCM check for new single-reference checkpoints and ordered dataset check for multi-take training. No mid-epoch state.",
            "10.36": "One backup with matching reports and takes across two swaps and a restart. No multi-version archive or reconstruction of missing legacy reports. See Training.md.",
            "12.02": "Zipformer produces Bengali script in explicit Bengali mode. Human speech evaluation pending. See SPEECH_EVALUATION.md",
            "12.04": "Four word edits in one nine-word mixed clip. See SPEECH_EVALUATION.md",
            "26.05": "Isolated English and Bengali Tiny Swara M jobs with WAV export. Speech only. See test_client.py and Python.md.",
            "26.07": "UTF-8 script or desktop JSON request to WAV. Verified swara_m output from Integrations. See Python.md.",
            **production_paths,
        }.get(ident, limit)
        status = (
            "Verified"
            if ident in verified
            else "Partially supported"
            if n in partial.get(i, [])
            else "Not started"
        )
        present = status != "Not started"
        rows.append(
            {
                "id": "VJ-" + ident,
                "category": family,
                "name": name,
                "reference": base + slug,
                "verificationDate": today,
                "referenceScope": "Related public category, not proof of an exact commercial feature",
                "description": f"{name} within {family.lower()}",
                "input": source,
                "output": result,
                "workflow": (place if present else "Proposed " + place) + " → " + name,
                "options": "See Manual.md for currently exposed controls"
                if present
                else "Not defined",
                "strategy": f"Extend {place} with a separately tested {name.lower()} workflow"
                if status != "Verified"
                else "Maintain regression coverage",
                "models": models,
                "dependencies": "WinUI, local engine or media service"
                if present
                else "Selection pending",
                "hardware": "x64 CPU evaluation" if present else "Not qualified",
                "sourceLicense": "AGPL-3.0-only for original code",
                "weightLicense": [v for k, v in licenses.items() if k in models]
                or ["Not applicable or not selected"],
                "status": status,
                "testCoverage": "Named evidence"
                if ident in verified
                else "Acceptance suite outstanding",
                "evidence": verified.get(
                    ident,
                    "Partial path in " + place + " • see Manual.md"
                    if present
                    else "None",
                ),
                "limitations": row_limit,
                "blockers": "None for the tested scope"
                if ident in verified
                else row_limit + " • verify " + name.lower(),
            }
        )
        if ident in ("14.13", "14.14", "14.15"):
            rows[-1].update(
                input="Imported local music or an existing music-tagged recording",
                output={"14.13": "Player selection", "14.14": "Filtered collection", "14.15": "Exported audio"}[ident],
                workflow="Music → Library or Saved → " + name,
                options="Search by title, sort, favorite, play and export",
                strategy="Qualify additional import formats, long recordings and missing files.",
                models="None for local assets",
                weightLicense=["Not applicable to imported audio"],
                testCoverage="Synthetic track import, star, search, player selection and identical exported WAV samples.",
                evidence="InterfaceReview.cs and docs/WINDOWS_VALIDATION.md",
                limitations="Local imported tracks only. No generated tracks or online catalog.",
                blockers="Check additional formats and missing files. Generation needs a separately licensed model.",
            )
        if ident == "12.07":
            rows[-1].update(
                workflow="Speech to text → Bengali → Word position → Play word",
                options="Observed starts, bounded playback, word-aware split and timed JSON",
                testCoverage="Local Zipformer tokens, two separated phrases, SQLite reload, playback, split, merge, edit and undo.",
                evidence=verified[ident] + " See recognition.py, CaptionTests.cs and SPEECH_EVALUATION.md.",
                limitations="Estimated starts only on matching Bangla Zipformer tokens. No alignment for English or translations.",
                blockers="None for the tested scope. Human alignment quality remains ungraded.",
            )
        if ident in ("12.02", "12.08", "12.15"):
            rows[-1].update(
                testCoverage="Bangla Zipformer separated a repeated Tiny Swara phrase across two seconds of silence. Chunk offsets, short gaps and cancellation tested.",
                evidence="recognition.py, test_bengali.py and docs/SPEECH_EVALUATION.md",
                limitations="Bengali phrase segments use sustained pauses. Sentence and word boundaries are approximate.",
                blockers="Noisy speech, long uninterrupted speech and real speakers need independent assessment.",
            )
        if ident == "11.05":
            rows[-1].update(
                workflow="Voice isolator → Reduce steady noise",
                models="Local spectrum estimate and overlap-add filter",
                weightLicense=["No weights required for the filter"],
                options="Noise selection, three reduction levels and an optional complementary recording",
                testCoverage="Held-out noise, synthetic Swara narration, exact sample sum, cancellation and rollback.",
                evidence="SteadyNoise.cs, SteadyNoiseTests.cs, NoiseReview.cs and docs/SPEECH_EVALUATION.md",
                limitations="Stationary noise in local mono PCM. No speaker extraction or music separation.",
                blockers="Nonstationary noise and real recordings need independent listening evaluation.",
            )
        if ident == "13.14":
            rows[-1].update(
                testCoverage="Two native playback actions stopped at frame 41,895. Stale transcript, alternate narrator, translated track and substituted dub rejected.",
                evidence="CuePlaybackTests.cs, DubLine.cs, SpeechDubReview.cs and docs/SPEECH_EVALUATION.md",
                options="Play original cue and Play dubbed cue. Mono source and latest matching dub.",
                blockers="None for alternating cue playback. Perceptual speech and video sync remain unmeasured.",
            )
        if ident in ("13.11", "13.17", "13.22"):
            rows[-1].update(
                testCoverage="Native mixed dub, revised cue, file substitution, independent PCM comparisons, silent spans and four exports.",
                evidence="DubLine.cs, VoiceProduction.cs, SpeechDubReview.cs, scripts/verify_speech_audio.py and docs/SPEECH_EVALUATION.md",
                limitations=row_limit if ident != "13.22" else "Selected local mono dub at 22,050 Hz. WAV, FLAC, MP3 and OGG.",
                blockers="None for original-model line replacement. Reference lines always regenerate."
                if ident == "13.17" else "Manual timings and distinct local voices. Human sync and listening checks remain open.",
            )
        if ident in ("10.29","10.36"):
            rows[-1].update(
                testCoverage="Failed rotation, rollback and retained staging files. Separate CPU training, resume, cancellation and inference.",
                evidence="speaker.py, test_speaker.py, CheckpointRecoveryTests.cs and Training.md",
                blockers="One previous checkpoint. Double failure requires private recovery. No real speaker evaluation.",
            )
        if ident == "08.09":
            rows[-1].update(
                testCoverage="Cancel at 79 percent and inject a separate failure at 85 percent. Reopen 4679 characters after a bookmark jump. Recover twelve chapters, retry a locked export, reuse the verified book and rebuild a substituted master.",
                evidence="test_narration.py, test_bilingual.py, LongReadingReview.cs, ReadingMarkTests.cs, DialogueReview.cs, verify_speech_audio.py, docs/WINDOWS_VALIDATION.md and docs/SPEECH_EVALUATION.md",
                blockers="Twelve short chapters and two cold restarts tested. Full-length books, prolonged operation and real disk exhaustion remain unqualified.",
            )
        if ident == "08.36":
            rows[-1].update(
                testCoverage="Level and pause fixtures, damaged header and payload, incomplete frames, duplicate data, invalid rate metadata, block alignment, valid padded chunks and extensible PCM.",
                workflow="Open a take → review levels and quiet passages → seek to a warning → export the retained selection",
                evidence="Audio/Player.cs, Audio/Media.cs, ParagraphReview.cs, DialogueReview.cs, AudioRecoveryTests.cs and docs/SPEECH_EVALUATION.md",
                limitations="Local PCM checks, signal measurements and decoder errors. No perceptual quality scoring.",
                blockers="None for these local signal checks. Perceptual listening and true-peak metering are outside the verified scope.",
            )
        if ident == "09.05":
            rows[-1].update(
                limitations="Voice design can render a reading with an existing narrator. Character notes cannot generate a new voice.",
                blockers="A licensed local text-to-voice identity model and evaluation are still required.",
                evidence="The existing narrator path is tested in SpeechDubReview.cs. Identity generation is unavailable.",
            )
        if ident == "08.29":
            rows[-1].update(
                input="Verified original full reading and an explicit start and end time",
                output="A new full-length project take",
                workflow="Audio Studio → Audio cleanup → select range → Emphasize selection → Export",
                options="Up to 2, 4 or 6 dB, with tapered edges and peak protection.",
                models="Local PCM processing",
                weightLicense=["Not applicable"],
                testCoverage="Bengali, English and both mixed narrators, undo, redo, restart, unchanged surrounding audio, invalid and private inputs.",
                evidence=verified[ident] + " See AudioRecoveryTests.cs, CoreVoiceReview.cs and WINDOWS_VALIDATION.md.",
                limitations="Level emphasis in original speech. No text alignment, neural stress or private profile editing.",
                blockers="None for the selected audio interval.",
            )
        if ident == "08.19":
            rows[-1].update(
                workflow="Text to speech → Reading style → Generate speech → History → Export",
                options="Natural, Conversation, Storytelling, Calm, Lively, News and manual adjustment.",
                models="Tiny Swara, Piper",
                weightLicense=[licenses[k] for k in ("Tiny Swara", "Piper")],
                testCoverage="Preset matching, three timed mixed readings, original pitch, linked pauses, manual changes and restart.",
                evidence=verified[ident] + " See CoreVoiceReview.cs, VoiceReadingTests.cs and SPEECH_EVALUATION.md.",
                limitations="Speed and pauses on supported voices. Pitch on original standalone Tiny Swara only. No neural emotion model.",
                blockers="None for the tested presets. Perceived expressiveness needs listening tests.",
            )
        if ident == "09.13":
            rows[-1].update(
                input="Original voice and selected categories",
                output="Local category preferences and filtered list",
                workflow="Voice Library → Categories → Save categories → Filter voices",
                options="Narration, Dialogue, News, Learning, Audiobooks and Podcasts",
                models="No inference",
                dependencies="WinUI, local library",
                weightLicense=["Not applicable"],
                testCoverage="Multiple assignments, cancellation, filtered membership and restart.",
                evidence=verified[ident] + " See CoreVoiceReview.cs, VoiceReadingTests.cs and WINDOWS_VALIDATION.md.",
                limitations="Original voices only. Private profiles stay separate.",
                blockers="None for local original voice categories.",
            )
        if ident == "08.15":
            rows[-1].update(
                workflow="Create speech → Speaking speed → Generate speech → Projects → Export",
                options="0.60× to 1.60× on supported original narrators. Reset to 1.00×.",
                testCoverage="Six native readings at 0.80× and 1.25×. Three exact PCM exports and regional decimal parsing.",
                evidence=verified[ident] + " See SpeakingSpeedReview.cs, TakeSpeedTests.cs and SPEECH_EVALUATION.md.",
                blockers="None for the tested voices and rate pair. No perceived pace or quality score.",
            )
        if ident == "08.16":
            rows[-1].update(
                workflow="Text to speech → Bengali → Original Tiny Swara voice → Voice pitch",
                options="Lower 3 through Natural to Higher 3. Reset and restore from draft.",
                testCoverage="Measured F0 and sample length on both voices, desktop selection, retry, settings and restart.",
                evidence=verified[ident] + " See test_bengali.py, BengaliSpeechReview.cs and SPEECH_EVALUATION.md.",
                limitations="Relative original-voice settings. No precise tuning, reference, MMS, English or mixed pitch.",
                blockers="None for the tested scope",
            )
        if ident == "08.14":
            rows[-1].update(
                workflow="Text to Speech → Preview → stop sample → export the selected take",
                testCoverage="12,000 tied rows, cancellation and retry, missing, truncated and substituted WAVs, absent candidates, adjacent playback, 4,096 extra native rows and three exact exports.",
                evidence=verified[ident] + " Five first-use previews and saved reading preference after restart. See CoreVoiceReview.cs, Library.cs, VoiceDesks.cs, AudioRecoveryTests.cs, ProductionTests.cs, ParagraphReview.cs, verify_speech_audio.py and docs/WINDOWS_VALIDATION.md.",
                limitations="Five bundled samples in the local Core edition. Substitution detection for saved audio requires a recorded PCM identity.",
                blockers="None for tested playback. Physical listening checks remain open.",
            )
        if ident == "08.01":
            rows[-1].update(
                testCoverage="43 identical-source switch comparisons. Fifteen additional pairs reduced 22 language changes to five. 84 unchanged cadence windows, 16 held-out readings and 36 spelling probes. Script-specific phrase readings, native Swara synthesis, restart and exact WAV export.",
                evidence="speech_join.py, MixedReadingReview.cs and SPEECH_EVALUATION.md",
                blockers="Two distinct voices. Listener, accent and expressive delivery evaluation remain open.",
            )
        if ident == "08.04":
            rows[-1].update(
                models="Tiny Swara, Piper",
                weightLicense=[licenses[k] for k in ("Tiny Swara", "Piper")],
                options="Mixed, Tiny Swara F or M with Piper, paragraph and sentence gaps, project pronunciation",
                testCoverage="43 paired switches in 24 readings, missing Piper, exact 381658-frame mixed metric export and 30 switches on each route. Seven additional optional words, project separation, paragraph keys and 252959-frame restart export.",
                evidence=verified[ident]+" See MixedReadingReview.cs, test_speech_join.py, test_narration.py and SPEECH_EVALUATION.md.",
                limitations="Bengali and English only. Separate speakers. No other languages, cross-language identity or listener rating verified.",
                blockers="None for these two installed original voices. Shared speaker identity remains open.",
            )
        if ident == "08.05":
            rows[-1].update(
                testCoverage="Two same-source voice comparisons, 5 test frequencies, 6 local dialogue timings, 5 timetable readings and 8 temperature readings.",
                evidence="adapters.py, test_bilingual.py, test_bangla_text.py and docs/SPEECH_EVALUATION.md",
                blockers="Resolve unit recognition variants and obtain independent Bengali listener evaluation.",
            )
        if ident == "08.13":
            rows[-1].update(
                workflow="Voice Library → Compatible with script → Use in speech → Generate speech → reopen → Export",
                testCoverage="Mixed to Bengali transition, project pronunciation, missing MMS review, incompatible input, pitch availability, selected take retained, two projects, cold restart and independent WAV comparisons.",
                evidence=verified[ident] + " See VoiceSelectionReview.cs, SignatureTests.cs, verify_speech_audio.py and docs/WINDOWS_VALIDATION.md.",
                limitations="Original Tiny Swara F and M and mixed Piper. Personal references, regional identity and acceptance of model terms remain independent.",
                blockers="None for the tested voice choices.",
            )
        if ident == "08.12":
            rows[-1].update(
                workflow="Text to speech → Script actions → Render paragraphs → cancel → reopen project → render again",
                testCoverage="30 mixed lines, cancellation during 26, 25 hashes preserved, separate changed dictionary run, 2 exact WAV exports. Pre-commit interruption, damaged earlier audio and rollback also tested.",
                evidence=verified[ident] + " See ParagraphReview.cs, verify_speech_audio.py, PendingParagraphTests.cs and docs/WINDOWS_VALIDATION.md.",
                limitations="One partial batch per project. Original voices only. No physical power-loss, ticket-free recovery or full-book qualification.",
                blockers="None for tested original paragraph batches.",
            )
        if ident in ("08.10", "08.32"):
            rows[-1].update(
                workflow="Podcasts → choose speaker and turn → render turn → set pause → render episode → reopen and export",
                options="Original English, Bengali and mixed narrators. Independent turn pauses from 0 to 2000 ms.",
                testCoverage="Three-turn handoff, locked and substituted clips, cancelled and late work, reassembly, unpadded stems, project switch, backup, relaunch, gap reset and exact WAV.",
                evidence=verified[ident]+" See DialogueReview.cs, ProductionTests.cs, ScriptBackupTests.cs and docs/WINDOWS_VALIDATION.md.",
                limitations="Scripted turns. Two original voices in mixed narration. No guarantee of a shared speaker across languages.",
                blockers="None for the tested original turns. Listener evaluation and unscripted conversation remain open.",
            )
        if ident in ("08.37", "08.38", "08.39", "08.40"):
            rows[-1].update(
                testCoverage="Windows Save As for complete script, passage and dub. Reopened older reading independently decoded at 83,224 frames. Locked, cancelled and mismatched exports.",
                options="22,050 Hz mono local player export using the Windows file picker",
                evidence="Media.cs, AudioRecoveryTests.cs, BengaliSpeechReview.cs, scripts/verify_speech_audio.py and docs/SPEECH_EVALUATION.md",
                limitations="22,050 Hz mono. WAV and FLAC sample verification. MP3 and OGG source check and decoded frame count. Lossy waveforms differ.",
                blockers="None for tested local exports. Other input formats and physical listening are outside this scope.",
            )
        if ident == "08.31":
            rows[-1].update(
                workflow="Text to speech → Render selection → Audio Studio → Open full reading → Replace passage",
                options="Original-voice retry, explicit time bounds, optional edge blend, new version, session undo and redo",
                output="Separate passage and optional linked full-length revision",
                testCoverage="Failed request, identical drafts, cold starts, duplicate phrases, sample comparisons, corrupt source, export and project switch.",
                evidence="PassageRetryTests.cs, PassageInsert.cs, AudioRecoveryTests.cs, BengaliSpeechReview.cs and docs/SPEECH_EVALUATION.md",
                limitations="Same script, project and original narrator. Manual timing. Short takes leave silence. No private-profile recovery.",
                blockers="None for the tested original-voice scope. Automatic alignment and listening quality remain open.",
            )
        if ident == "19.18":
            rows[-1].update(
                workflow="Audio Studio → Crop selection or Speech to text → Save word clip",
                input="Verified library recording and a time range",
                output="New WAV in the library",
                options="New mono version, Undo, Redo and export",
                testCoverage="Native nested crops, PCM comparisons, transcript retention, stale source, cancellation and existing-file safety.",
                evidence=verified[ident] + " See AudioCrop.cs, AudioRecoveryTests.cs and SPEECH_EVALUATION.md.",
                limitations="Mono 22,050 Hz PCM only. Session undo. Word boundaries are estimates.",
                blockers="None for this local scope",
            )
        if ident == "08.41":
            rows[-1].update(
                workflow="Player → Export → AIFF or M4A → Save As",
                options="AIFF 16-bit PCM or Apple Lossless M4A at 22,050 Hz mono",
                testCoverage="Real Windows picker, selected passage, repaired episode and dub. Locked files, truncated output, cancellation and wrong source.",
                evidence=verified[ident] + " See AudioRecoveryTests.cs and SPEECH_EVALUATION.md.",
                limitations="Mono local exchange files. Compatibility with third-party editors has not been qualified.",
                blockers="None for tested exports",
            )
        if ident == "08.34":
            rows[-1].update(
                testCoverage="Native A/B switching, named and unnamed scripts, unavailable take, project switch, restart, forget, restore and sample-exact WAV export. Two mixed voices with optional Bengali phrase readings, explicit pair replacement and interrupted timing change.",
                evidence="TakePairTests.cs, TakeReview.cs, BengaliSpeechReview.cs, MixedReadingReview.cs, docs/SPEECH_EVALUATION.md and docs/WINDOWS_VALIDATION.md",
                limitations="Saving is limited to one same-script pair of original readings per project, including automatically saved scripts. Listening quality is ungraded.",
                blockers="None for the tested local comparison scope. Hardware listening is separate.",
            )
        if ident == "08.28":
            rows[-1].update(
                workflow="Text to speech → Advanced settings → Sentence pause and Paragraph pause",
                options="Linked or separate, 0 through 2000 ms per boundary. A newline replaces the sentence gap.",
                testCoverage="CR, LF, CRLF, joined Bengali sentences, quoted English stops, mixed script, zero gap, long chunks, restart, silent frame counts and selected PCM in 12 exports.",
                evidence=verified[ident] + " See test_bilingual.py, BengaliSpeechReview.cs and SPEECH_EVALUATION.md.",
                limitations="Added silence only. Perceived rhythm and model prosody require listening tests.",
            )
        if ident in ("08.25", "08.26", "08.27"):
            rows[-1].update(
                testCoverage="Bengali clock periods and case endings, dates, taka and offsets. Native morning and midnight render. Five local timetable readings. Explicit temperatures for Bengali narration.",
                evidence="bangla_text.py, narration.py and BengaliSpeechReview.cs. See SPEECH_EVALUATION.md.",
            )
        if ident == "08.25":
            rows[-1].update(
                testCoverage="Bengali dates, clocks, prices, temperature, English titles, initials, measure endings, Swara vowel signs after Bengali RRA and four tested genitives. Sixteen held-out RRA phrases and seven genitive contexts on both original voices. Mixed reference phrase onset tested separately on six new contexts. Standalone ছোট্ট retained both stops in 12 new readbacks.",
                evidence="narration.py, swara.py, test_narration.py, test_bangla_text.py and SPEECH_EVALUATION.md",
                blockers="Ambiguous abbreviations, compound identifiers, proper names and other context-dependent expansions remain open.",
            )
        if ident == "08.26":
            rows[-1].update(
                testCoverage="Indian and western groupings, BDT before and after an amount in five paired wrappers with 10/10 price readbacks, Bengali units after English labels, hyphenated endings, code versus quantity, mobile groups, source positions, speed readbacks, en dash ranges with 4/4 readbacks and exact 338073-frame native restart export.",
                evidence="test_bangla_text.py, test_narration.py and SPEECH_EVALUATION.md. Eighteen digit sequences across both Swara voices including 4-3-4 and 5-2-2-2, nine mixed phone renders and four spaced percentages. Eight held-out Bengali and four mixed speed targets. Independent native export comparison.",
                blockers="Unlabelled codes, other phone layouts and listener assessment remain open. Nested wrappers are excluded.",
            )
        if ident == "12.05":
            rows[-1].update(
                testCoverage="English, automatic, Bengali translation and automatic again on one cached Whisper model. Ten fixed bilingual clips compared for warnings and target recognition.",
                evidence="recognition.py, test_roundtrip.py and docs/SPEECH_EVALUATION.md",
                limitations="Automatic detection chooses a language per window. Short mixed clips can be misclassified.",
            )
        if ident == "08.27":
            rows[-1].update(
                testCoverage="Bengali measurement forms, same-line dotted name prefixes, identifier rejection, English text and mixed offsets. Compared eight real voice samples and four controls.",
                evidence=verified[ident] + " See BengaliSpeechReview.cs, test_narration.py, test_bangla_text.py and docs/SPEECH_EVALUATION.md.",
                limitations="Supported Bengali titles, number marker, metric units and English Dr. The dotted Bengali name prefix needs a following Bengali word on the same line.",
                blockers="Other meanings, unsupported abbreviations and listener evaluation remain outside this check.",
            )
        if ident in ("08.22", "08.23"):
            rows[-1].update(
                workflow="Text to speech → Pronunciation → Use rules from → Save rules",
                options="Shared dictionary or rules specific to one named script",
                testCoverage="Line endings, ordered replacement, generated audio, Bengali ASR, original text, cold restart, project switching and backup. Optional Bengali phrase readings on original voices, cancellation and exact selected WAV after restart.",
                evidence=verified[ident] + " See BengaliSpeechReview.cs, ProjectTests.cs and SPEECH_EVALUATION.md.",
                limitations="Ordered case-insensitive text replacement. No phoneme or contextual disambiguation.",
                blockers="None for text replacements on the tested original narrator.",
            )
        if ident == "08.33":
            scope_limit = "Editor filters up to 100 recent original project takes and displays 50 matches. Full history loads additional rows on request."
            rows[-1].update(
                testCoverage="Bengali query, voice and date, two measured waveforms, comparison, selected PCM on restart, guarded deletion and rollback.",
                evidence="CoreVoiceReview.cs, InterfaceReview.cs, ParagraphReview.cs, TakeRemovalTests.cs and docs/WINDOWS_VALIDATION.md",
                limitations=scope_limit,
                blockers="None for local speech history. Storage device failure and simultaneous application instances remain unqualified.",
            )
        if ident == "08.07":
            rows[-1].update(
                models="Tiny Swara, Piper",
                weightLicense=[licenses[k] for k in ("Tiny Swara", "Piper")],
                options="Mixed language, Tiny Swara F + Piper, speed, independent pauses and optional Bengali loanwords",
                testCoverage="BengaliSpeechReview.cs and test_bilingual.py. Windows Generate through exact selected WAV and an independent long render.",
                limitations="Only two ordinary voices. No shared speaker identity, naturalness or accent qualification.",
            )
        if i == 22 and present:
            flow_limit = "One ordered audio chain up to eight effects. Bounded canvas, session history, no branching or cache."
            rows[-1].update(
                workflow="Visual flows → " + name,
                input="Ordinary library audio and an ordered recipe",
                output="New WAV or validation feedback",
                options="Audio ports, compatible effects, movement, zoom, presets, order, render through a step, cancel and replay",
                models="Local FFmpeg audio filters",
                dependencies="WinUI, local library, FFmpeg",
                evidence="AudioFlow.cs, FlowDesk.cs, CreativeFlowBoard.cs, FlowTests.cs, MediaDeskChecks.cs and CreativeReview.cs",
                testCoverage="Validation, ordering, cancellation, source preservation and replay. Pointer and accessibility checks remain.",
                limitations=flow_limit,
                blockers=flow_limit + " Verify " + name.lower() + " independently.",
            )
        if ident in ("25.18", "25.19"):
            rows[-1].update(
                workflow="Projects, Audiobooks or Podcasts → Back up or Restore",
                input="Single saved original-voice project or local VJB file",
                output="Local backup file or separate restored project",
                options="Text, draft settings, takes, comparison pair, selected revision, ordered chapters or turns, locks and matching master",
                testCoverage="Native pickers for three project types, reopening, PCM checks, wrong order, rollback, corrupt files, cancellation and partial book.",
                evidence=verified[ident] + " See ScriptBackupTests.cs and SPEECH_EVALUATION.md.",
                limitations="One script (200 takes), episode or book (500 sections). 4 MiB of metadata and 2 GiB of PCM. Unencrypted. No models or private profiles.",
                blockers="No full library snapshot or cloud synchronization.",
            )
        if ident == "25.21":
            rows[-1].update(
                workflow="Asset library → Find duplicates → Show all audio",
                input="Ordinary local mono PCM recordings",
                output="Read-only groups by sample rate and PCM digest",
                options="Search within matches, inspect project usage, clear results or rescan",
                testCoverage="Windows scan on restored books and episodes, independent decoder, invalid files, changed audio, different rates and cancellation.",
                evidence=verified[ident] + " See DuplicateAudio.cs, AudioRecoveryTests.cs and SPEECH_EVALUATION.md.",
                limitations="Snapshot of mono 16-bit recordings only. Excludes private paths, references, conversions and cloned speech. No similarity score.",
                blockers="None for the exact local comparison.",
            )
        if ident == "25.23":
            rows[-1].update(
                workflow="Restore script, Restore episode, Restore book or Asset library → Locate WAV",
                options="New copy of an original-voice project or recovery of a missing verified WAV",
                testCoverage="Windows file pickers and fresh process. Three chapter and three turn masters, selected speech edit, partial copy and rollback.",
                evidence=verified[ident] + " See ProductionBackup.cs and SPEECH_EVALUATION.md.",
                limitations="Requires a matching file or a previously saved backup. No private reference relink or media reconstruction.",
                blockers="None for these three local project types.",
            )
        if ident == "25.06":
            rows[-1].update(
                workflow="Projects or Asset library → Set collection → Collection filter",
                options="One editable label per library entry",
                evidence="LibraryDesk.cs, SupportReview.cs and PolishReview.cs",
                testCoverage="Bilingual collection saved and filtered after navigation. Separate title lookup among 200 scripts with long Bengali names.",
                limitations="Flat collections only. No file moves or multiple labels.",
                blockers="Nested folders and multi-tag organization remain open.",
            )
        if ident in production_paths or ident in ("12.18", "12.19", "12.20", "12.21", "15.06", "15.08", "19.16", "19.23", "19.24"):
            item = rows[-1]
            if i == 12:
                item["reference"] = base + "eleven-creative/playground/speech-to-text"
            elif i == 13:
                item["reference"] = (
                    base + "eleven-creative/products/dubbing/dubbing-studio"
                )
            if ident in ("10.29", "12.15", "13.11", "13.14", "13.17"):
                item["workflow"] = {10:"Voice training", 12:"Subtitle editor", 13:"AI dubbing"}[i] + " → " + name
            elif ident == "12.23":
                item.update(
                    input="Up to 24 individual Bengali words and local audio",
                    output="Vocabulary-biased transcript",
                    workflow="Speech to text → Bengali → Bengali word hints → Transcribe",
                    options="Local per-recording vocabulary, batch and individual transcription",
                    models="Zipformer",
                    weightLicense=[licenses["Zipformer"]],
                    testCoverage="Decoder prompt, scope, cancellation, unprompted controls, source persistence and four caption formats.",
                    evidence="recognition.py, test_bengali.py, BengaliSpeechReview.cs and SPEECH_EVALUATION.md",
                    blockers="Limited Bengali samples. English and translated tracks do not accept hints.",
                )
            else:
                desk = {
                    10: "Voice training and Training dashboard",
                    11: "Voice changer",
                    12: "Speech to text and Subtitle editor",
                    13: "AI dubbing",
                    15: "Sound effects",
                    19: "Audio Studio",
                    20: "Audiobooks and Podcasts",
                    27: "Local workspace",
                }[i]
                item.update(
                    workflow=desk + " → " + name,
                    options="See MEDIA_WORKFLOWS.md",
                    evidence=verified.get(
                        ident,
                        "MediaDeskChecks.cs, CaptionTests.cs and ProductionTests.cs. See WINDOWS_VALIDATION.md for tested scope.",
                    ),
                    testCoverage="Local subset. See WINDOWS_VALIDATION.md",
                    limitations=verified.get(ident, row_limit),
                )
                if ident == "13.06":
                    item.update(
                        workflow="AI dubbing → Speaker label → Voice reference → Apply voice to speaker",
                        options="Apply or reset across labelled cues on one track, including hidden cues",
                        evidence=verified[ident] + " See SpeechDubReview.cs and SPEECH_EVALUATION.md.",
                        testCoverage="Synthetic source and OpenVoice reference, abort, stale edits, undo and redo, exact length and gaps.",
                        limitations=row_limit,
                    )
                if ident in ("13.02", "13.23", "19.03", "19.44"):
                    item.update(
                        input="Authorized video and local soundtrack",
                        output="Video with selected audio",
                        workflow="Video Studio → " + name,
                        evidence="MediaDeskChecks.cs, ProductionTests.cs and decoded frame and audio comparison in WINDOWS_VALIDATION.md",
                    )
                if i == 15:
                    item.update(
                        evidence=verified.get(ident, row_limit),
                        weightLicense=["Not applicable to the procedural renderer"],
                    )
                    if not present:
                        item.update(
                            input="Description and duration",
                            models="Unselected",
                            weightLicense=["Pending"],
                            options="No local prompt model",
                            testCoverage="Not started",
                        )
                if i == 27:
                    item.update(
                        input="Local session and ordinary asset headers",
                        output="Workspace settings or aggregate summary",
                        models="No model",
                        weightLicense=["Not applicable"],
                    )
                if ident in ("12.18", "12.19", "12.20", "12.21"):
                    item.update(
                        input="Corrected local timed cues",
                        output=name,
                        models="No model",
                        weightLicense=["Not applicable"],
                    )
        if ident in conditioning_paths:
            rows[-1].update(
                workflow="Instant Voice Cloning and My voices → " + name,
                input="Authorized samples, selected script and scoped voice permission",
                output="Local reference profile, preview or private take",
                models="OpenVoice V2 ONNX, Tiny Swara, Piper",
                weightLicense=[
                    "See VOICE_MODEL_COMPARISON.md for distinct model, export and data terms"
                ],
                options="See INSTANT_VOICE_CLONING.md for the supported controls",
                strategy="Preserve revision-bound authorization and evaluate with consenting speakers",
                evidence="V9 Windows review, DatasetTests.cs and scripts/check_conditioning.py. See WINDOWS_VALIDATION.md.",
                testCoverage="Functional subset only. Human evaluation pending.",
            )
        if ident == "09.01":
            rows[-1].update(
                testCoverage="Synthetic mixed two-reference preview, switch and gap measurements, private restart, six exports, missing samples, cancellation and withdrawal.",
                evidence="CloneReview.cs, test_conditioning.py, test_speech_join.py, docs/SPEECH_EVALUATION.md and docs/WINDOWS_VALIDATION.md.",
            )
        if ident in ("09.14", "09.15", "09.16", "09.21", "09.22"):
            rows[-1].update(
                workflow="My voices or Voice library → Reference-conditioned voices → " + name,
                input="Local protected profile metadata",
                output="Filtered profiles or version-checked metadata",
                models="No inference needed for metadata",
                weightLicense=["See INSTANT_VOICE_CLONING.md for profile prerequisites"],
                options="Private search, favorite filter, tags and speech variety labels",
                strategy="Preserve Windows protection and source authorization",
                evidence=verified.get(ident, row_limit) + " See DatasetTests.cs and BengaliSpeechReview.cs.",
                testCoverage="Two synthetic profiles, bilingual search, editing, reopen, preview bytes and withdrawal.",
                limitations=row_limit,
            )
        if ident in ("10.08", "10.17"):
            rows[-1].update(
                evidence="DatasetTests.cs and native regional inventory in BengaliSpeechReview.cs",
                testCoverage="Sylhet and Sunamganj, overlap, duplicate PCM, missing media, expiry and withdrawal.",
                limitations=row_limit,
            )
        if ident == "10.27":
            rows[-1].update(
                workflow="Voice Training → Start training → Training run",
                options="Current phase, absolute epoch and a conditional remaining-time estimate",
                testCoverage="Isolated clock, worker API, synthetic single and multi-take CPU cancellation and resume.",
                evidence="training.py, speaker.py, test_training_progress.py, ProductionTests.cs and Training.md",
                limitations="Three stable full epochs per attempt. No estimate for preparation, short or stalled jobs.",
                blockers="Long-run calibration, live device switching and physical GPU qualification remain open.",
            )
        if ident == "10.28":
            rows[-1].update(
                workflow="Training dashboard → Epoch report and recordings → Export metrics",
                options="Save numeric CSV for the active checkpoint",
                output="Seven numeric fields per epoch, empty optional diagnostics for older files",
                testCoverage="Round-trip floats, optional columns, stale revision, cancellation and rollback.",
                evidence="CheckpointHistory.cs, TrainingDesk.cs, Tests.cs and Training.md",
                limitations=row_limit,
                blockers="Raw training events and a full history across sessions remain out of scope.",
            )
        if ident in ("10.29", "10.30", "10.33"):
            rows[-1].update(
                evidence="test_engine.py, test_speaker.py and Training.md",
                testCoverage="Synthetic CPU weight changes, per-epoch validation audio, reference checks and resume.",
                limitations=row_limit,
            )
        if ident in ("20.06", "20.07", "20.11", "20.13", "20.15", "20.18", "20.21", "20.22"):
            rows[-1].update(
                workflow="Audiobooks and Podcasts → " + name,
                options="Chapter order, narrator, locks, individual render, assemble and export",
                testCoverage="Interrupted chapter save, book switch, chapter reorder, locked guest recovery and exact WAV sequences.",
                evidence="DialogueReview.cs, ProductionTests.cs, scripts/verify_speech_audio.py and SPEECH_EVALUATION.md",
                limitations="Local chapter and turn assembly. No distribution service or embedded chapter markers.",
                blockers="Long books and perceptual quality need independent evaluation.",
            )
        if ident in ("20.21", "20.22"):
            rows[-1].update(
                options="Render, open saved audio, select the player export format and save",
                testCoverage=verified[ident],
                evidence=verified[ident] + " See SPEECH_EVALUATION.md and DialogueReview.cs.",
                limitations="Local assembled audio only. No embedded chapter markers or distribution.",
                blockers="None for the tested scope",
            )
        if ident in ("20.11", "20.15", "20.18"):
            rows[-1].update(
                testCoverage="Verified section locks, refusal of substituted guest playback, isolated repair and numbered host and guest WAVs.",
                options="Lock, unlock, render one section, export the recording or numbered sections",
                evidence="DialogueReview.cs, ProductionTests.cs, AudioRecoveryTests.cs and SPEECH_EVALUATION.md",
                limitations="Chapters and scripted turns only. No automatic speaker identification or paragraph splitting.",
            )
        if ident == "20.20":
            rows[-1].update(
                workflow="Audiobooks → Export chapters → Select folder",
                options="One numbered mono WAV per completed chapter",
                testCoverage="Windows folder picker, comparison to every source, cancellation, project changes and conflict protection",
                evidence=verified[ident] + " See SectionFile.cs and SPEECH_EVALUATION.md.",
                limitations="Local WAV files. Choose a new output folder for each version.",
                blockers="None for the tested scope",
            )
        if ident == "20.14":
            rows[-1].update(
                workflow="Audiobooks and Podcasts → Render → Signal summary",
                options="Review levels and long pauses before exporting",
                testCoverage="Silent mix rejection, long pauses, low RMS and near-full samples",
                evidence="ProductionAudio.cs, ProductionTests.cs and SPEECH_EVALUATION.md",
                limitations="Signal checks only. No transcript alignment or pronunciation score.",
                blockers="Independent listening and speech alignment pending.",
            )
        if ident in dataset_paths:
            rows[-1].update(
                workflow="Dataset manager → " + name,
                input="Authorized local source and permission record",
                output="Private revision or recording check",
                models="No model required for local dataset work",
                weightLicense=["No weights used by Dataset manager"],
                options="See DATASET_MANAGER.md for private recordings and checks",
                strategy="Maintain the isolated local path and close the listed gaps",
                evidence="V8 Windows review and DatasetTests.cs. See WINDOWS_VALIDATION.md for scope.",
                testCoverage="Staging only, hardware pending"
                if ident == "10.01"
                else "Scoped local checks, full acceptance pending",
            )
for n, line in enumerate(
    (docs / "discovery.tsv").read_text(encoding="utf8").splitlines(), 1
):
    family, name, slug, source, result, alternative, blocker = line.split("\t")
    rows.append(
        {
            "id": f"VJ-28.{n:02}",
            "category": family,
            "name": name,
            "reference": base + slug,
            "verificationDate": today,
            "description": f"{name} from {source}",
            "input": source,
            "output": result,
            "workflow": f"{source} → {result}",
            "options": "Review pending",
            "strategy": blocker,
            "models": "Unselected",
            "dependencies": blocker,
            "hardware": "Unqualified",
            "sourceLicense": "AGPL-3.0-only for original code",
            "weightLicense": "No weights selected",
            "status": "Researching",
            "testCoverage": "None",
            "evidence": "Index entry only",
            "limitations": blocker,
            "blockers": blocker,
            "alternative": alternative,
        }
    )
    if n == 6:
        assert name == "Voice remixing"
        rows[-1].update(
            options="Existing narrator, direct reading, speed, original Bengali pitch, pause and project handoff",
            testCoverage="Direct natural and adjusted readings, draft preservation, dictionary substitution, script handoff and WAV checks",
            evidence="VoiceReadingTests.cs, SpeechDubReview.cs and docs/SPEECH_EVALUATION.md",
            limitations="Saved readings use existing voices. No voice identity transformation from instructions.",
        )
assert len({r["id"] for r in rows}) == len(rows)
for r in rows:
    if r["status"] == "Verified":
        print(r["id"], r["name"])
counts = Counter(r["status"] for r in rows)
# Keep protocol operations distinct from the user workflow denominator.
operations = {}
schemas = [
    Path(".local") / (i + ".json")
    for i in [
        "openapi-api-reference",
        "openapi-api-reference-2",
        "asyncapi-api-reference",
        "asyncapi-api-reference-2",
        "asyncapi-elevenagents",
    ]
]
for path in schemas:
    spec = json.loads(path.read_text(encoding="utf8"))
    for endpoint, methods in spec.get("paths", spec.get("channels", {})).items():
        for method, detail in methods.items():
            if method not in [
                "get",
                "post",
                "put",
                "patch",
                "delete",
                "publish",
                "subscribe",
                "head",
                "options",
            ]:
                continue
            key = method.upper() + " " + endpoint
            args = detail.get("parameters", [])
            opts = [
                a["name"]
                for a in args
                if "name" in a
                and a["name"].lower() not in ("xi-api-key", "authorization")
            ]
            required = [a["name"] for a in args if a.get("required") and "name" in a]
            formats = detail.get("requestBody", {}).get("content", {})
            for content in formats.values():
                schema = content.get("schema", {})
                if "$ref" in schema:
                    schema = spec["components"]["schemas"].get(
                        schema["$ref"].split("/")[-1], {}
                    )
                opts.extend(schema.get("properties", {}))
                required.extend(schema.get("required", []))
            out = [
                v
                for k, a in detail.get("responses", {}).items()
                if k.startswith("2")
                for v in a.get("content", {})
            ]
            if key not in operations:
                operations[key] = {
                    "id": "API-" + hashlib.sha256(key.encode()).hexdigest()[:12],
                    "category": detail.get("tags", ["WebSocket"])[0],
                    "name": key,
                    "reference": base + path.stem.replace("-", "/", 1) + ".json",
                    "verificationDate": today,
                    "input": sorted(set(required)),
                    "formats": list(formats),
                    "options": sorted(set(opts)),
                    "output": sorted(set(out)),
                    "status": "Researching",
                    "description": "Public protocol operation indexed by method and resource. Empty fields require schema review.",
                    "workflow": "Compare request and response with a local task",
                    "strategy": "Evaluate semantics without duplicating hosted infrastructure",
                    "models": "Unassessed",
                    "dependencies": "Protocol mapping pending",
                    "hardware": "Unassessed",
                    "sourceLicense": "No third-party code imported",
                    "weightLicense": "Unassessed",
                    "testCoverage": "None",
                    "evidence": "Public schema only",
                    "limitations": "No wire compatibility claim",
                    "blockers": "Per-operation acceptance tests",
                }
screens = design_index.design_index(rows)
design_index.render(screens)
audit = {
    "designScreens": screens,
    "date": today,
    "groups": len({r["category"] for r in rows}),
    "counts": counts,
    "workflows": rows,
    "protocolOperations": list(operations.values()),
}
snapshot = docs / "FEATURE_PARITY_MATRIX.json"


def functional(entry):
    """Compare functional evidence independently of the design review."""
    return {
        k: v
        for k, v in entry.items()
        if k not in ("verificationDate", "acceptance", "designRef")
    }


if snapshot.exists():
    previous = json.loads(snapshot.read_text(encoding="utf8"))
    # Regenerating the index does not re-evaluate unchanged workflows or API entries.
    for section in ("workflows", "protocolOperations"):
        old = {row["id"]: row for row in previous[section]}
        for row in audit[section]:
            prior = old.get(row["id"])
            if prior and functional(prior) == functional(row):
                row["verificationDate"] = prior["verificationDate"]
snapshot.write_text(
    json.dumps(audit, ensure_ascii=False, indent=2) + "\n", encoding="utf8"
)
summary = f"{len(rows)} workflow requirements in {audit['groups']} categories. {counts['Verified']} verified for the stated local scope ({100 * counts['Verified'] / len(rows):.2f}%), {counts['Partially supported']} partial and {counts['Not started']} not started. {counts['Researching']} additional workflows under research are included in the denominator. {len(operations)} distinct documented protocol operations are indexed separately."
print(summary)
md = [
    "# Workflow coverage",
    today,
    summary,
    "This is a scoped local acceptance ratio, never a percentage of the entire vendor product. API operations may overlap workflows. Counts exclude protocol entries. The JSON contains evidence, related category links, planned inputs and outputs and a separate REST and WebSocket field index. Row numbers follow scope.json. Append new entries to retain IDs.",
    "| ID | Category | Workflow | Local status | Evidence or gap | [Design](reverse-engineering/SCREEN_ANALYSIS.md) |",
    "|---|---|---|---|---|---|",
]
for r in rows:
    md.append(
        f"| {r['id']} | {r['category']} | [{r['name']}]({r['reference']}) | {r['status']} | {r['evidence'] if r['status'] == 'Verified' else r['limitations']} | {r['designRef']} |"
    )
(docs / "FEATURE_PARITY_MATRIX.md").write_text(
    "\n\n".join(md[:4]) + "\n\n" + "\n".join(md[4:]) + "\n", encoding="utf8"
)
