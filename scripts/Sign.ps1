#requires -Version 7.4
param(
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{40}$')][string]$Thumbprint,
    [Parameter(Mandatory)][string]$Path,
    [Parameter(Mandatory)][uri]$TimestampServer
)
$ErrorActionPreference = "Stop"
$PSNativeCommandUseErrorActionPreference = $true
if ($TimestampServer.Scheme -ne "https") { throw "Use an HTTPS timestamp server." }
$file = Get-Item -LiteralPath $Path
if ($file.Extension -notin @(".exe",".msi")) { throw "Only sign application binaries." }
signtool sign /sha1 $Thumbprint /fd SHA256 /tr $TimestampServer.AbsoluteUri /td SHA256 $file.FullName
signtool verify /pa /v $file.FullName
