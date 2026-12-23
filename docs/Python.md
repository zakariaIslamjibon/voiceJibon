# Python client and command line

Available in the development tree after 0.1.0-preview.1. This is a source-only developer tool. Set up the virtual environment using [Development.md](Development.md), install an eligible model through the desktop and work from the repository root. Use a UTF-8 text file as input. Script text stays out of shell history when you create the file in an editor.

## Narration

Save a short script as passage.txt in your private working folder. In PowerShell use a new destination for each render.

```powershell
.venv/Scripts/python ai-engine/voicejibon_client.py "$HOME/passage.txt" "$HOME/narration.wav" --speed 1.05 --pause 240
```

For mixed Bengali and English scripts select both base packs. Use the following only if you qualify for and accept [MMS noncommercial terms](../THIRD_PARTY_NOTICES.md).

```powershell
.venv/Scripts/python ai-engine/voicejibon_client.py "$HOME/passage.txt" "$HOME/mixed.wav" --voice auto --noncommercial
```

Supported voice choices are en, bn, auto, swara and swara_m. Both Bengali Tiny Swara choices use the swara pack. Speed is 0.6 to 1.6 for English and Tiny Swara. MMS and Auto require the default speed of 1. Pause is in milliseconds from 0 through 3000. Limit scripts to 50,000 characters. The CLI returns JSON with the byte count on success. Existing output files are preserved. Use Ctrl+C while waiting to request cancellation.

## Native speech request

Open Automation and choose **Integrations**. Enter text for Piper English or either Tiny Swara voice and set speed and pause. **Save request** writes a plain JSON document with action, voice, text, speed and pause. Protect the script as user data. The in-window form survives navigation until closed. The app does not execute external commands.

For a file saved in your private home folder, run this from the source repository.

```powershell
.venv/Scripts/python ai-engine/voicejibon_client.py "$HOME/request.json" "$HOME/reading.wav" --request
```

Choose a fresh WAV path. The client rejects other fields, actions, references and unsupported packs. It runs speech through a separate local worker. The request contains no local file paths, model permissions or session material. See [model terms](../THIRD_PARTY_NOTICES.md) for attribution.

## Python job control

Run Python from the virtual environment with ai-engine as the working directory or on the import path.

```python
from pathlib import Path
from voicejibon_client import local_session

with local_session(("en",)) as client:
    print([m["id"] for m in client.health()["models"] if m["installed"]])
    job = client.submit("The ferry leaves at dawn.")
    print(client.status(job)["state"])
    client.wait(job, timeout=90)
    client.export(job, Path.home() / "ferry.wav")
```

For several passages, reuse one session. Call client.cancel(job) to request cancellation. Export completed audio before leaving the context. Only speech is wrapped. Raw contracts appear in [API.md](API.md).

The client launches an authenticated child under the source virtual environment and copies only selected catalog files to a private temporary workspace. Budget extra disk for those copies. It makes no installation or removal requests. Temporary jobs do not appear in the desktop library. Closing the context releases the child and temporary data during normal execution. A system crash may leave temporary files. A WAV exported to a synced directory can be copied by your sync provider.

For Tiny Swara use --voice swara (female) or --voice swara_m (male) with Bengali text. Both accept speed values from 0.6 to 1.6. Install the shared swara pack through AI models.
