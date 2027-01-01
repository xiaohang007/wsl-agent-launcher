$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. "$root\scripts\Launcher.ps1"
. "$root\scripts\Setup.ps1"
function Assert-True($condition,[string]$name) { if (!$condition) { throw "Failed: $name" } }
function Assert-Rejected([scriptblock]$test,[string]$message) {
    try { & $test } catch { if ($_.Exception.Message -match $message) { return }; throw }
    throw "Expected failure: $message"
}
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("LauncherTest-"+[guid]::NewGuid())
[void][IO.Directory]::CreateDirectory($tmp)
try {
    $absent = @{state='absent'}
    $helpers = @('WSL-Rescue','docker-desktop-data','docker-desktop')
    $names = $helpers + 'Ubuntu-22.04'
    Assert-True ((Select-LauncherDistribution $names 'Ubuntu-22.04' $absent) -eq 'Ubuntu-22.04') 'prefer default'
    Assert-True ((Select-LauncherDistribution $names 'WSL-Rescue' $absent) -eq 'Ubuntu-22.04') 'skip rescue'
    Assert-True ((Select-LauncherDistribution $names '' $absent) -eq 'Ubuntu-22.04') 'missing default'
    Assert-True (!(Select-LauncherDistribution $helpers 'docker-desktop' $absent)) 'manual choice'
    Assert-True (!(Select-LauncherDistribution @() '' $absent)) 'no distro'
    Assert-True ((Select-LauncherDistribution @('Ubuntu','Debian') 'Debian' $absent) -eq 'Debian') 'prefer Debian'
    Assert-True ((Select-LauncherDistribution $names 'Ubuntu-22.04' @{state='present';distribution='WSL-Rescue'}) -eq 'WSL-Rescue') 'preserve manual choice'
    # Exercise the exact registration command under a normal token with a harmless stand-in.
    $sample = Join-Path $tmp "launcher's test & (1).txt"
    [IO.File]::WriteAllText($sample,'approved fixture')
    $digest = (Get-FileHash -LiteralPath $sample).Hash
    $body = New-LauncherRegistrationCommand $sample $digest
    Assert-True (!$body.Contains('"') -and !$body.Contains($sample) -and !$body.Contains('.ps1')) 'fixed UAC command'
    $operation = 'Appx\Add-AppxPackage -Path $path -AllowUnsigned -ErrorAction Stop'
    Assert-True ($body.Contains($operation)) 'registration operation'
    $stub = $body.Replace($operation, 'if (!$stream.CanRead) { throw ''Stream closed'' }')
    $result = Start-Process "$PSHOME\powershell.exe" -NoNewWindow -Wait -PassThru -ArgumentList (
        '-NoProfile -NonInteractive -Command "' + $stub + '"')
    Assert-True ($result.ExitCode -eq 0) 'registration argument round trip'
    [IO.File]::WriteAllText($sample,'changed fixture')
    Assert-Rejected { & ([scriptblock]::Create($stub)) } 'Package changed'
    Assert-Rejected { New-LauncherRegistrationCommand $sample 'invalid' } 'Invalid package hash'
    $info = @{installed=$false; expectedIdentity=$true; ready=$true; selected='Ubuntu'; distributions=@('Ubuntu')
        windows11x64=$true; terminalAlias=$true; wsl=$true; packageStatus='Ok'; settings=@{state='absent'}}
    $v = [version]'2.2.1.0'
    Assert-True ((Get-LauncherPlan $info $v) -eq 'install') 'fresh install'
    $info.installed=$true
    $info.version='2.0.0.0'
    Assert-True ((Get-LauncherPlan $info $v) -eq 'upgrade') 'upgrade'
    $info.version='2.2.1.0'
    Assert-True ((Get-LauncherPlan $info $v) -eq 'verify') 'same version'
    Assert-Rejected {Get-LauncherPlan $info '2.0.0.0'} 'downgrade'
    $info.expectedIdentity=$false
    Assert-Rejected {Get-LauncherPlan $info $v} 'family'
    $info.expectedIdentity=$true
    $path = Join-Path $tmp 'settings.json'
    New-LauncherDefaults Ubuntu @('qoder','codex','wsl') $path
    $settings = Get-LauncherSettings $path
    Assert-True (($settings.enabled -join ',') -eq 'codex,qoder') 'detected presets only'
    $before = [IO.File]::ReadAllText($path)
    Assert-True ($before.StartsWith('{"language":"auto","menu":true,') -and !$before.Contains('"full"')) 'canonical safe defaults'
    New-LauncherDefaults Debian @('wsl') $path
    Assert-True ($before -ceq [IO.File]::ReadAllText($path)) 'preserve existing settings'
    $invalid = $before | ConvertFrom-Json
    $invalid.agents[-1].permission='full'
    [IO.File]::WriteAllText($path,($invalid | ConvertTo-Json -Depth 6))
    Assert-True ((Get-LauncherSettings $path).state -eq 'unreadable') 'unsupported permission'
    $fallback = Join-Path $tmp 'fallback.json'
    New-LauncherDefaults Ubuntu @('wsl') $fallback
    Assert-True (((Get-LauncherSettings $fallback).enabled -join ',') -eq 'wsl') 'Bash fallback'
    [IO.File]::WriteAllText($path,'{broken')
    Assert-True ((Get-LauncherSettings $path).state -eq 'unreadable') 'malformed JSON'
    $menu = @{folder=$true;background=$true;filesPresent=$true;blockedScopes=@();pcManagerRecord=$true;explorerClick='notTested'}
    function Get-LauncherEnvironment { $info }
    function Get-LauncherMenu { $menu }
    function Find-LauncherTools { 'wsl'; 'codex' }
    $info.settings=@{state='unreadable'}
    $report=Get-LauncherReport -ProbeTools
    Assert-True (!$report.toolsChecked -and 'checkSettings' -in $report.issues) 'skip probe on damaged settings'
    $info.settings=$settings
    $report=Get-LauncherReport -ProbeTools
    Assert-True (($report.issues -join ',') -eq 'enabledToolsMissing' -and $report.missing[0] -eq 'qoder') 'missing enabled agent'
    $menu.blockedScopes=@('HKLM')
    $settings.menu=$false
    $menu.background=$false
    $report=Get-LauncherReport
    Assert-True ('menuBlocked' -in $report.issues -and 'menuDisabled' -in $report.issues -and 'registrationIncomplete' -in $report.issues) 'distinct menu states'
    Assert-True ($report.menu.explorerClick -eq 'notTested') 'honest verification'
    if (Test-Path "$root\WslTrio.msix") {
        $pkg=Get-LauncherPackage $root
        Assert-True ($pkg.version -eq $v) 'MSIX manifest'
        $archive = [IO.Compression.ZipFile]::OpenRead($pkg.path)
        try {
            Assert-True ($archive.GetEntry('Launcher.ico').Length -gt 0) 'bundled notification icon'
            Assert-True ($archive.GetEntry('Shortcut.exe').Length -gt 0) 'bundled shortcut'
            $manifest=[xml][IO.File]::ReadAllText("$root\package\AppxManifest.xml")
            $task=$manifest.SelectSingleNode("//*[local-name()='StartupTask']")
            Assert-True ($task.TaskId -eq 'ExplorerShortcut' -and $task.Enabled -eq 'false') 'shortcut opt-in'
            foreach ($file in 'codex-color','claudecode-color','antigravity-color','opencode','qoder-color','deepseek-color','githubcopilot','opencode-dark','qoder-color-dark','githubcopilot-dark') {
                $entry = $archive.GetEntry("Icons/$file.png")
                Assert-True ($entry.Length -gt 0) "bundled $file"
            }
            Assert-True ($archive.GetEntry('Icons/LICENSE.txt').Length -gt 0) 'icon license'
        } finally { $archive.Dispose() }
        Copy-Item "$root\SHA256.txt" $tmp
        [IO.File]::WriteAllText("$tmp\WslTrio.msix",'wrong')
        Assert-Rejected {Get-LauncherPackage $tmp} 'checksum mismatch'
    }
    Write-Host 'PASS: plans, safe defaults, preservation, invalid JSON, diagnostics, optional MSIX verification'
} finally { Remove-Item -LiteralPath $tmp -Recurse -Force }
