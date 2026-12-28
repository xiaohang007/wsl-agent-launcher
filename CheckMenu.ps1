$ErrorActionPreference = 'Stop'
$pkg = Get-AppxPackage -Name Local.WslTrio
if (!$pkg) { throw 'WSL Trio is not registered for this user.' }
Write-Host 'Package:' $pkg.PackageFullName $pkg.Status
$manifest = Get-AppxPackageManifest $pkg
$menus = $manifest.SelectNodes("//*[local-name()='FileExplorerContextMenus']/*[local-name()='ItemType']")
$blocked = $false
foreach ($type in 'Directory\Background','Directory') {
    $menu = $menus | Where-Object { $_.Type -eq $type }
    if (!$menu -or !$menu.Verb.Clsid) {
        Write-Warning "Missing registration for $type"
        continue
    }
    $id = ([guid]$menu.Verb.Clsid).ToString('B')
    Write-Host "Registered: $type $id"
    foreach ($scope in 'HKCU:', 'HKLM:') {
        $path = "$scope\Software\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked"
        if ((Test-Path -LiteralPath $path) -and ((Get-Item -LiteralPath $path).GetValueNames() -contains $id)) {
            Write-Warning "$type is blocked at $path. Review with the device administrator."
            $blocked = $true
        }
    }
}
if (!$blocked) { Write-Host 'No matching block entry found. Verify the menu in File Explorer.' }
