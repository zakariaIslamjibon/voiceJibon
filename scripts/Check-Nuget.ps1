#requires -Version 7.4
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location (Split-Path $PSScriptRoot)
$report = dotnet list VoiceJibon.sln package --vulnerable --include-transitive --format json | ConvertFrom-Json
if (!$report.projects -or $report.problems -or $report.projects.frameworks.topLevelPackages.vulnerabilities -or
    $report.projects.frameworks.transitivePackages.vulnerabilities) { throw 'NuGet advisory check failed' }
