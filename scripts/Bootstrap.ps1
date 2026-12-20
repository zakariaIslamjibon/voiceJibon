#requires -Version 7.4
$ErrorActionPreference = "Stop"
$PSNativeCommandUseErrorActionPreference = $true
Set-Location (Split-Path $PSScriptRoot)
if (!$IsWindows) { throw "Build on Windows x64" }
if (!(Test-Path .venv/Scripts/python.exe)) { uv venv --python 3.12.14 --managed-python .venv }
$python = ".venv/Scripts/python.exe"
& $python -c 'import sys; assert sys.version_info[:2] == (3, 12)'
$locks = Get-Content ai-engine/requirements-dev.txt
$locks | Where-Object { $_ -notmatch '^torch==' } | uv pip install --python $python --no-deps -r -
$torch = $locks | Where-Object { $_ -match '^torch==' }
uv pip install --python $python --no-deps --index-url https://download.pytorch.org/whl/cpu $torch
uv pip check --python $python
dotnet restore VoiceJibon.sln
