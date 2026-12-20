#requires -Version 7.4
param([switch]$Cuda, [switch]$Installed)
$ErrorActionPreference = "Stop"
$PSNativeCommandUseErrorActionPreference = $true
Set-Location (Split-Path $PSScriptRoot)
$python = ".venv/Scripts/python.exe"
$runtime = ".local"
if ($Installed) {
    $runtime = Join-Path $env:LOCALAPPDATA 'Programs/voiceJibon/engine'
    if (!(Test-Path "$runtime/accelerator.py")) { throw "Install a GPU-capable voiceJibon build first." }
} else {
    uv pip install --python $python --target .local/dml --no-deps --require-hashes -r scripts/DirectML.txt
}
if ($Cuda) {
    $env:UV_HTTP_TIMEOUT = "600"
    $pins = Get-Content scripts/Cuda.txt
    $pins | Where-Object { $_ -notmatch '^setuptools==' } | uv pip install --python $python --target "$runtime/cuda" --no-deps --index https://download.pytorch.org/whl/cu132 -r -
    $pins | Where-Object { $_ -match '^setuptools==' } | uv pip install --python $python --target "$runtime/cuda" --no-deps -r -
}
$env:VJ_ACCELERATION = "gpu"
if ($Installed) { $python = "$runtime/python.exe" }
& $python -B -c "import sys;sys.path.insert(0,'ai-engine') if not sys.flags.isolated else None;import accelerator;print(accelerator.status());print('Weight updates:',accelerator.training_backend())"
