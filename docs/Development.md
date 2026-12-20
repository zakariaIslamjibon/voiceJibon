# Development on Windows x64

Use PowerShell 7, Git, uv and a .NET SDK capable of targeting .NET 10. The reference machine used SDK 11.0.101, .NET 10.0.16, Python 3.12.14 and WiX 4.0.6. The NuGet lock pins the desktop graph. Run from a clean checkout in a short path.

```powershell
./scripts/Bootstrap.ps1
dotnet build VoiceJibon.sln -c Release
dotnet test tests/VoiceJibon.Tests -c Release
.venv/Scripts/python -m pytest ai-engine -q
dotnet run --project src/VoiceJibon.Desktop -c Release
```

Running from bin starts the repo virtual environment. The app uses the same local database as the installer. For real model tests install the relevant packs, then set VJ_MODELS to the verified local models folder. Only do this for eligible noncommercial MMS evaluation.

```powershell
$env:VJ_MODELS = Join-Path $env:LOCALAPPDATA 'voiceJibon/models'
.venv/Scripts/python -m pytest ai-engine -qs
./scripts/Package.ps1
```

Set VJ_SWARA_TESTS=1 alongside VJ_MODELS to test Tiny Swara and Bangla Zipformer. Use a trusted local model directory. For a desktop test profile publish with `dotnet publish src/VoiceJibon.Desktop -c Release -p:VoiceJibonUITest=true -o .local/preview`. The resulting voiceJibonPreview.exe writes only test library data under preview-data in that output directory. Keep test artifacts private. Do not rename an existing WinUI executable. Keep its matching PRI and XBF files.

To enable the optional GPU runtime, follow [Acceleration.md](Acceleration.md) before packaging. Outputs are under artifacts/v0.2.1.

The package script builds the portable folder, CPython runtime, third-party inventory, ZIP, English per-user MSI and SHA-256 manifest. Use a fresh artifacts directory. The smoke script checks ordered child startup, shutdown and authenticated requests in a temporary data directory. It optionally uses locally installed models. Do not publish binaries until the distribution review is complete. Source CI excludes all model downloads.

After installing your local MSI, run `.venv/Scripts/python scripts/verify_install.py` to compare the two package digests and every expected file across the ZIP, portable build and installation. Use a trusted local build directory. This detects mismatches and does not authenticate the publisher. To test live GitHub channel selection set `$env:VJ_TEST_RELEASE_FEED = '1'` before the .NET test command. The default suite skips this network check.

For a signed distribution provide a trusted Windows code-signing certificate and the Windows SDK signtool. Run scripts/Sign.ps1 against the executable before archiving and the MSI after building. Record a new signed manifest separately. Never put private keys in this tree.

For the coverage ledger, fetch the official OpenAPI and AsyncAPI specifications using scripts/Research.ps1, then run scripts/audit.py. The coverage snapshot is date-specific. Keep the order in docs/scope.json stable and verify status changes by hand.
