param([string]$ExpectedVersion)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\Launcher.ps1"
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
$report=Get-LauncherReport -ProbeTools -ExpectedVersion $ExpectedVersion
$report | ConvertTo-Json -Depth 6
if (!$report.registrationChecksPassed) { exit 2 }
