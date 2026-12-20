# Third-party materials and distribution review
This preview is for local evaluation. The build inventory in sbom.cdx.json includes development dependencies. The licenses folder collects available package notices. Review corresponding sources and all native redistributables before distribution. The AGPL applies to original code only.

* [Windows App SDK](https://github.com/microsoft/WindowsAppSDK), WinUI, Windows SDK, WebView2 loader, VC runtimes and .NET components carry their own Microsoft terms and notices. Review the redistribution list for the exact binaries. CommunityToolkit, NAudio and EF Core use MIT. Serilog uses Apache-2.0. SQLite is public domain, with separate wrapper licenses.
* [Piper](https://github.com/OHF-Voice/piper1-gpl) 1.9.2 is GPL-3.0-or-later. The package includes eSpeak NG and other materials. Preserve their notices and supply corresponding source on distribution. Review combination under section 13 of the GPL and AGPL. Review libsndfile LGPL conditions and relinking.
* [FFmpeg](https://ffmpeg.org/legal.html) 9.0.2 essentials is supplied through imageio-ffmpeg from Gyan's builds. The wrapper's license does not cover all codecs. Review the actual configure flags, GPL obligations, codec patents and corresponding source before distribution.
* Python, NumPy, FastAPI, Uvicorn, Pydantic, ONNX Runtime, PyTorch CPU and Whisper.cpp retain their upstream licenses and notices. Verify the CPython standalone build notices and full transitive inventory before external use.

## Optional model downloads
See ai-engine/catalog.py for SHA-256 pins and revision paths in the source tree. No weights are included. Do not infer speaker permissions from software licensing.

* [Piper LJ Speech](https://huggingface.co/rhasspy/piper-voices/blob/c6f97394e50f7b497d4c739188a49a0f1b532767/en/en_US/ljspeech/medium/MODEL_CARD) by Bryce Beattie. The repository lists MIT, the model card specifies public-domain training data. Confirm standalone weight terms before redistribution or commercial reliance.
* [Meta MMS Bengali](https://huggingface.co/facebook/mms-tts-ben) by Meta AI, Pratap et al., via [naklitechie ONNX conversion](https://huggingface.co/naklitechie/mms-tts-bn-ONNX), [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/). Noncommercial only. Retain attribution and identify changes. No claims of endorsement.
* [OpenVoice V2](https://github.com/myshell-ai/OpenVoice) by MyShell and MIT, [Miyauel ONNX conversion](https://huggingface.co/Miyauel/openvoice-v2-onnx), MIT. Training produces a modified output layer. Include applicable notices if sharing.
* [Whisper](https://github.com/openai/whisper) by OpenAI, via [whisper.cpp Q5](https://huggingface.co/ggerganov/whisper.cpp), MIT. The tiny model makes mistakes.

The SPDX [AGPL-3.0-only text](https://github.com/spdx/license-list-data/blob/main/text/AGPL-3.0-only.txt) is included for review alongside the [GNU original](https://www.gnu.org/licenses/agpl-3.0.html).
