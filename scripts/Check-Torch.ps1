#requires -Version 7.4
# Supplement the full requirements audits. Never rewrite the installed CPU pin.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$repo = Split-Path $PSScriptRoot
$pins = @(Get-Content -LiteralPath (Join-Path $repo 'ai-engine/requirements-dev.txt') |
    Where-Object { $_ -match '^torch==' })
if ($pins.Count -ne 1 -or $pins[0] -notmatch '^torch==(\d+\.\d+\.\d+)\+cpu$') {
    throw 'Expected one pinned CPU Torch package. Review the new build format.'
}
$upstream = $Matches[1]
$python = Join-Path $repo '.venv/Scripts/python.exe'
$installed = & $python -I -c "import importlib.metadata as m; print(m.version('torch'))"
if ("torch==$installed" -cne $pins[0]) { throw 'Torch installation differs from the development pin.' }
$audit = Join-Path $repo '.venv/Scripts/pip-audit.exe'
$file = New-TemporaryFile
try {
    foreach ($check in @(
        @{ Service = 'osv'; Version = $installed }
        @{ Service = 'pypi'; Version = $upstream }
    )) {
        "torch==$($check.Version)" | Set-Content -LiteralPath $file.FullName -Encoding ascii
        $raw = & $audit --no-deps --disable-pip --timeout 20 --format json -s $check.Service -r $file.FullName
        $report = $raw | ConvertFrom-Json
        if (@($report.dependencies).Count -ne 1) { throw 'Expected one dependency in the audit result.' }
        $dep = $report.dependencies[0]
        if ($dep.name -ne 'torch' -or $dep.version -cne $check.Version -or
            $dep.skip_reason -or $dep.vulns -isnot [array] -or $dep.vulns.Count -ne 0) {
            throw "Incomplete or vulnerable Torch result from $($check.Service)."
        }
        Write-Output "Checked torch $($check.Version) using $($check.Service). No matching advisory reported."
    }
}
finally {
    Remove-Item -LiteralPath $file.FullName
}
