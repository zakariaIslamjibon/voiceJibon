#requires -Version 7.4
$ErrorActionPreference = "Stop"
Set-Location (Split-Path $PSScriptRoot)
New-Item -ItemType Directory -Force -Path .local | Out-Null
foreach ($schema in @("openapi/api-reference","openapi/api-reference-2","asyncapi/elevenagents","asyncapi/api-reference","asyncapi/api-reference-2")) {
    $dest = ".local/" + $schema.Replace("/", "-") + ".json"
    Invoke-WebRequest -Uri "https://elevenlabs.io/docs/$schema.json" -OutFile $dest
    $spec = Get-Content -Raw $dest | ConvertFrom-Json -AsHashtable -Depth 100
    if (!$spec.paths -and !$spec.channels) { throw "Invalid specification in $dest" }
}
