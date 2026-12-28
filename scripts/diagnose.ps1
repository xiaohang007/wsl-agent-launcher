param([switch]$ProbeTools)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\Launcher.ps1"
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
Get-LauncherReport -ProbeTools:$ProbeTools | ConvertTo-Json -Depth 6
