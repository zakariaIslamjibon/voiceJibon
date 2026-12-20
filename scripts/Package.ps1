#requires -Version 7.4
$ErrorActionPreference = "Stop"
$PSNativeCommandUseErrorActionPreference = $true
Set-Location (Split-Path $PSScriptRoot)
if (Test-Path artifacts/v0.2.0/portable) { throw "Use a clean checkout to avoid including stale files." }
$python = ".venv/Scripts/python.exe"
if (!(Test-Path .local/wix.exe)) { dotnet tool install --tool-path .local wix --version 4.0.6 }
.local/wix.exe extension add WixToolset.UI.wixext/4.0.6
dotnet publish src/VoiceJibon.Desktop -c Release --no-restore -o artifacts/v0.2.0/portable
Get-ChildItem artifacts/v0.2.0/portable -Filter *.pdb -Recurse -File | Remove-Item
& $python scripts/runtime.py
& $python scripts/inventory.py
& $python scripts/verify_engine.py artifacts/v0.2.0/portable/engine/python.exe
& $python scripts/archive.py
& $python installer/package.py
& $python scripts/manifest.py
Get-Content artifacts/v0.2.0/SHA256SUMS.txt
