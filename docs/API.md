# Local API v1
In Automation, open **Developer API**. Refresh reads the local worker health and live HTTP schema. Filter by method or path. **Save schema** exports the document without session credentials. The separate WebSocket event route is documented below. Run the engine test module as a script after any schema change and compare the generated [contract](openapi.json) with the running worker.

For speech jobs, see the [Python client and CLI](Python.md). The client uses an isolated workspace.

The desktop owns its child. An integration can instead launch a separate local child with the same library root. Avoid concurrent edits to shared files. See scripts/verify_engine.py for a complete isolated Python example and [OpenAPI](openapi.json) for request types.

Start engine/python.exe -B engine/server.py with pipes. Write a random 32-byte secret encoded as 64 hex characters and a line break to stdin. Read a single decimal port from stdout. Keep stdin open. Send an Authorization header with Bearer, one space and that secret. Use only 127.0.0.1 and disable proxying. Closing the input ends the server. Browser Origin headers are rejected. No persistent user API key is exposed.

| Method | Path | Result |
|---|---|---|
| GET | /v1/health | Hardware summary and SHA-verified catalog |
| POST | /v1/jobs | 202 and a job ID |
| GET | /v1/jobs/{id} | Status, progress, optional captions and metrics |
| DELETE | /v1/jobs/{id} | Request cooperative cancellation |
| GET | /v1/audio/{id} | WAV response with byte ranges |
| WebSocket | /v1/events/{id} | JSON updates until terminal state |
| GET | /openapi.json | Authenticated schema |

```json
{"action":"speech","voice":"en","text":"The ferry leaves at dawn.","speed":1.0,"pause":180}
```

For multi-take training pass action inspect or train, consent true, a profile ID and an ordered dataset array of 3–12 distinct local audio IDs starting with the profile. The last ID is held out. Inspect returns a report array without training. Progress includes metrics after each epoch. During weight updates, the optional training object reports phase, epoch, lastEpoch and nullable seconds remaining. Preparation and terminal states return null. Resume uses absolute epoch numbers and fresh timing samples. See [training](Training.md). Omitting dataset on train retains single-reference mode.

Job actions include speech, transcribe, train, install, unload and remove. Use local audio IDs, never arbitrary paths. Set consent only with explicit permission. Set noncommercial only for permitted MMS use. Final states are done, failed and cancelled. 401 indicates invalid authentication, 422 invalid data and 429 a full queue. The process keeps up to 256 recent job records. Audio can outlive that history. This protocol is independent of any hosted vendor API.
