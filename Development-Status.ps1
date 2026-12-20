#requires -Version 7.4
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$python = Join-Path $PSScriptRoot '.venv/Scripts/python.exe'
if (!(Test-Path -LiteralPath $python)) { throw 'Prepare this checkout with scripts/Bootstrap.ps1 first.' }
& $python -I "$PSScriptRoot/scripts/development.py" status
exit $LASTEXITCODE
