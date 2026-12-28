# Build a local installer archive from an explicit list, never from a working directory glob.
param([switch]$Personal)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. "$PSScriptRoot\Setup.ps1"
$package = Get-LauncherPackage $root
$version = ([xml][IO.File]::ReadAllText("$root\package\AppxManifest.xml")).Package.Identity.Version
if ($package.version -ne [version]$version) { throw 'Stale package. Run build.cmd.' }
$files = @('WslTrio.msix','SHA256.txt','Install.cmd','Install.ps1','Uninstall.cmd',
    'CheckMenu.cmd','CheckMenu.ps1','RefreshMenu.cmd','RefreshMenu.ps1',
    'scripts/Launcher.ps1','scripts/Setup.ps1','scripts/diagnose.ps1','scripts/verify.ps1',
    'package/Icons/NOTICE.txt','package/Icons/LICENSE.txt','LICENSE')
$suffix = ''
if ($Personal) {
    $suffix = '-Personal'
    $files += 'QuickStart.txt'
} else {
    $files += @('docs/screenshots/context-menu.png','docs/screenshots/terminal.png','docs/screenshots/settings.png',
    'README.md','README.en.md','SECURITY.md','CHANGELOG.md','CONTRIBUTING.md','INSTALL_AGENT.md','docs/troubleshooting.md','docs/configuration.md')
}
$dist = Join-Path $root 'dist'
[void][IO.Directory]::CreateDirectory($dist)
$file = Join-Path $dist "WSL-Agent-Launcher-$($package.version.ToString(3))-x64$suffix.zip"
$temp = "$file.$([guid]::NewGuid()).tmp"
try {
    $zip = [IO.Compression.ZipFile]::Open($temp,'Create')
    try {
        foreach ($f in $files) {
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $root $f),$f)
        }
    } finally { $zip.Dispose() }
    Move-Item -LiteralPath $temp -Destination $file -Force
} finally { if ([IO.File]::Exists($temp)) { [IO.File]::Delete($temp) } }
$hash = (Get-FileHash -LiteralPath $file).Hash
[IO.File]::WriteAllText("$file.sha256","$hash  $([IO.Path]::GetFileName($file))"+[Environment]::NewLine,[Text.Encoding]::ASCII)
Write-Host "$file SHA256 $hash"
