#requires -Version 7.4
[CmdletBinding()]
param(
    [ValidateRange(1, 6)][int]$MaxTasks = 2,
    [ValidateRange(2, 120)][int]$Minutes = 45,
    [switch]$VerifyOnly,
    [ValidatePattern('^[0-9a-f]{40}$')][string]$ReviewedCommit
)
$ErrorActionPreference = 'Stop'
$python = Join-Path $PSScriptRoot '.venv/Scripts/python.exe'
if (!(Test-Path -LiteralPath $python)) { throw 'Prepare this checkout with scripts/Bootstrap.ps1 first.' }
$options = @('--tasks', $MaxTasks, '--minutes', $Minutes)
if ($VerifyOnly) { $options += '--verify' }
if ($ReviewedCommit) { $options += @('--publish', $ReviewedCommit) }
& $python -I "$PSScriptRoot/scripts/development.py" resume @options
exit $LASTEXITCODE
