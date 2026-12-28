[CmdletBinding(DefaultParameterSetName='Install')]
param(
    [Parameter(ParameterSetName='Verify')][switch]$VerifyOnly,
    [Parameter(ParameterSetName='Install')][switch]$Plan,
    [Parameter(ParameterSetName='Install')][switch]$Initialize,
    [Parameter(ParameterSetName='Elevated',Mandatory=$true)][switch]$InstallOnly,
    [Parameter(ParameterSetName='Elevated',Mandatory=$true)][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$ExpectedHash
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\scripts\Launcher.ps1"
. "$PSScriptRoot\scripts\Setup.ps1"
$target = Get-LauncherPackage $PSScriptRoot
if ($VerifyOnly) { Write-Host "Verified MSIX $($target.version) SHA256 $($target.hash)"; return }
if ($InstallOnly -and $ExpectedHash -ne $target.hash) { throw 'Package changed after UAC request.' }
$info = Get-LauncherEnvironment
$action = Get-LauncherPlan $info $target.version
$initializeNow = $Initialize -and $action -eq 'install' -and $info.settings.state -eq 'absent'
if ($Plan) {
    [Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
    [ordered]@{action=$action; targetVersion=$target.version.ToString(); currentVersion=$info.version
        ready=$info.ready; initialize=$initializeNow; requiresElevation=($action -ne 'verify')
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
if ($Initialize -and $admin) { throw 'Start -Initialize as your normal user. Only package registration needs elevation.' }
if ($initializeNow) { $tools = @(Find-LauncherTools $info.selected) }
Write-Host 'Unsigned test MSIX. Windows requires administrator approval and installation may affect all users.'
if (!$admin) {
    if ($InstallOnly) { throw 'Administrator approval is required for installation.' }
    $child = Start-Process -FilePath "$PSHOME\powershell.exe" -Verb RunAs -Wait -PassThru -ArgumentList (
        '-NoProfile -ExecutionPolicy RemoteSigned -File "' + $PSCommandPath + '" -InstallOnly -ExpectedHash ' + $target.hash
    )
    if ($child.ExitCode) { throw 'Installation failed. Check the AppX deployment log.' }
} else {
    Add-AppxPackage -Path $target.path -AllowUnsigned
    if ($InstallOnly) { return }
}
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
