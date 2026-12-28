param([switch]$VerifyOnly, [switch]$InstallOnly)
$ErrorActionPreference = 'Stop'
$package = Join-Path $PSScriptRoot 'WslTrio.msix'
$hash = (Get-Content -LiteralPath "$PSScriptRoot\SHA256.txt" -Raw).Trim()
if ($hash -notmatch '^[0-9A-F]{64}$' -or (Get-FileHash -LiteralPath $package).Hash -ne $hash) {
    throw 'Package checksum mismatch. Rebuild before installing.'
}
Write-Host "Verified SHA256 $hash"
if ($VerifyOnly) { return }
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
Write-Host 'WSL Trio installed.'
try {
    & "$PSScriptRoot\RefreshMenu.ps1"
} catch {
    Write-Warning "Installed, but automatic menu refresh failed. Run RefreshMenu.cmd to retry. $($_.Exception.Message)"
}
