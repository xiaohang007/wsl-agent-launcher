[CmdletBinding(DefaultParameterSetName='Install')]
param(
    [Parameter(ParameterSetName='Verify')][switch]$VerifyOnly,
    [Parameter(ParameterSetName='Install')][switch]$Plan,
    [Parameter(ParameterSetName='Install')][switch]$Initialize
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\scripts\Launcher.ps1"
. "$PSScriptRoot\scripts\Setup.ps1"
$target = Get-LauncherPackage $PSScriptRoot
if ($VerifyOnly) { Write-Host "Verified MSIX $($target.version) SHA256 $($target.hash)"; return }
$info = Get-LauncherEnvironment
$action = Get-LauncherPlan $info $target.version
$initializeNow = $Initialize -and [bool]$info.selected -and $action -eq 'install' -and $info.settings.state -eq 'absent'
if ($Plan) {
    [Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
    [ordered]@{action=$action; targetVersion=$target.version.ToString(); currentVersion=$info.version
        ready=$info.ready; selected=$info.selected; initialize=$initializeNow; requiresElevation=($action -ne 'verify')
        settings=$info.settings.state; sha256=$target.hash} | ConvertTo-Json
    return
}
if ($action -eq 'verify') {
    Write-Host 'Version already registered. No installation or configuration changes.'
    & "$PSScriptRoot\CheckMenu.ps1"
    return
}
if (!$info.ready) { throw 'Check Windows 11 x64, WSL 2 distribution and wt.exe via scripts\diagnose.ps1.' }
if ($info.settings.state -eq 'unreadable') { throw 'Check existing settings before upgrading.' }
$principal = [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
$admin = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if ($admin) { throw 'Start as your normal user. Only package registration needs elevation.' }
if (!$info.selected) { Write-Warning 'Open WSL Agent Launcher after installation to choose a trusted WSL 2 distribution.' }
if ($initializeNow) { $tools = @(Find-LauncherTools $info.selected) }
Write-Host 'Unsigned test MSIX. Windows requires administrator approval and installation may affect all users.'
$registration = New-LauncherRegistrationCommand $target.path $target.hash
$child = Start-Process -FilePath "$PSHOME\powershell.exe" -WorkingDirectory ([Environment]::SystemDirectory) -Verb RunAs -Wait -PassThru -ArgumentList (
    '-NoProfile -NonInteractive -Command "' + $registration + '"'
)
if ($child.ExitCode) { throw 'Installation failed. Check the AppX deployment log.' }
$current = Get-AppxPackage -Name Local.WslTrio
if (!$current -or $current.PackageFamilyName -ne $LauncherFamily -or
    [version]$current.Version -ne $target.version -or $current.Status -ne 'Ok') {
    throw 'Expected package not healthy for this Windows user. Run scripts\diagnose.ps1.'
}
Write-Host "WSL Agent Launcher $($current.Version) installed."
if ($initializeNow) { New-LauncherDefaults $info.selected $tools $LauncherSettings }
if ($action -eq 'upgrade' -and ([version]$info.version).Major -eq 1) {
    Start-Process -FilePath (Join-Path $current.InstallLocation 'Trio.exe') -ArgumentList '--migrate' -Wait
}
try { & "$PSScriptRoot\RefreshMenu.ps1" }
catch { Write-Warning "Installed, but menu refresh failed. Run RefreshMenu.cmd to retry. $($_.Exception.Message)" }
