param([switch]$VerifyOnly, [switch]$InstallOnly)
$ErrorActionPreference = 'Stop'
$package = Join-Path $PSScriptRoot 'WslTrio.msix'
$hash = (Get-Content -LiteralPath "$PSScriptRoot\SHA256.txt" -Raw).Trim()
if ($hash -notmatch '^[0-9A-F]{64}$' -or (Get-FileHash -LiteralPath $package).Hash -ne $hash) {
    throw 'Package checksum mismatch. Rebuild before installing.'
}
Write-Host "Verified SHA256 $hash"
if ($VerifyOnly) { return }
$previous = Get-AppxPackage -Name Local.WslTrio
Write-Host 'Unsigned local MSIX. Windows requires administrator approval and installation may affect all users.'
$principal = [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
if (!$InstallOnly) { Write-Host "After installation, Explorer menus will refresh without closing folder windows." }
if (!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    if ($InstallOnly) { throw "Administrator approval is required for installation." }
    $child = Start-Process -FilePath "$PSHOME\powershell.exe" -Verb RunAs -Wait -PassThru -ArgumentList (
        '-NoProfile -ExecutionPolicy RemoteSigned -File "' + $PSCommandPath + '" -InstallOnly'
    )
    if ($child.ExitCode) { throw 'Installation failed.' }
} else {
    Add-AppxPackage -Path $package -AllowUnsigned
    if (!(Get-AppxPackage -Name Local.WslTrio)) { throw 'Package registration failed.' }
    if ($InstallOnly) { return }
}

# The original caller refreshes its own Explorer session once, after registration.
$current = Get-AppxPackage -Name Local.WslTrio
if (!$current -or ([version]$current.Version).Major -lt 2) { throw 'Version 2 is not registered for this user.' }
Write-Host 'WSL Agent Launcher installed.'
if ($previous -and ([version]$previous.Version).Major -eq 1) {
    Start-Process -FilePath (Join-Path $current.InstallLocation 'Trio.exe') -ArgumentList '--migrate' -Wait
}
try {
    & "$PSScriptRoot\RefreshMenu.ps1"
} catch {
    Write-Warning "Installed, but automatic menu refresh failed. Run RefreshMenu.cmd to retry. $($_.Exception.Message)"
}
