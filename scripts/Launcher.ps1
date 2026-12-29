# Shared by the diagnostic commands. Keep JSON free of paths, credentials and command strings.
$LauncherId = '{D53334D3-013F-4553-8FCB-9F88883037FA}'
$LauncherFamily = 'Local.WslTrio_0sfp603nkzazp'
$LauncherSettings = Join-Path $env:LOCALAPPDATA 'WSLAgentLauncher\settings.json'
$LauncherIds = @('codex','claude','agy','opencode','qoder','dsh','copilot','wsl')

function Get-LauncherSettings([string]$Path) {
    if (![IO.File]::Exists($Path)) { return @{state='absent'} }
    try {
        if ((Get-Item -LiteralPath $Path).Length -gt 512KB) { throw 'Size' }
        $s = [IO.File]::ReadAllText($Path) | ConvertFrom-Json -ErrorAction Stop
        if ($s.version -isnot [int] -or $s.language -isnot [string] -or $s.language -cnotin 'auto','en','zh' -or
            $s.distribution -isnot [string] -or $s.version -ne 1 -or $s.menu -isnot [bool] -or $s.agents -isnot [array] -or
            $s.agents.Count -notin (1..48) -or $s.distribution -notmatch '^[a-z0-9][a-z0-9._ -]{0,100}$') { throw 'Schema' }
        $enabled = @()
        foreach ($a in $s.agents) {
            if ($a.id -isnot [string] -or $a.name -isnot [string] -or
                $a.name -cnotmatch '\A[\p{L}\p{N}][\p{L}\p{N} ._+#()-]{0,31}\z' -or $a.name.EndsWith(' ') -or
                $a.color -isnot [string] -or $a.color -notmatch '\A#[0-9a-f]{6}\z' -or
                $a.permission -isnot [string] -or ($a.permission -cne 'default' -and
                ($a.permission -cne 'full' -or $a.id -cnotin 'codex','claude','agy')) -or
                $a.id -cnotin ($LauncherIds + 'custom') -or $a.enabled -isnot [bool]) { throw 'Agent' }
            if ($a.id -ceq 'custom') {
                if ($a.command -isnot [string] -or [string]::IsNullOrWhiteSpace($a.command) -or
                    $a.command.Length -gt 1024 -or $a.command -match '[\p{Cc}\p{Cf}]') { throw 'Command' }
            } elseif ($null -ne $a.command) { throw 'Unexpected command' }
            if ($a.enabled) { $enabled += $a.id }
        }
        return @{state='present'; distribution=$s.distribution; menu=$s.menu; enabled=$enabled}
    } catch { return @{state='unreadable'} }
}

# Mirrors Terminal.Preferred. An explicit selection always wins, even for a helper.
function Select-LauncherDistribution([string[]]$Names, [string]$SystemDefault, $Settings) {
    if ($Settings.state -eq 'present') { return $Settings.distribution }
    if ($Settings.state -ne 'absent') { return }
    $candidates = @($Names | Where-Object { $_ -and $_ -notmatch '^(wsl-rescue|docker-desktop|rancher-desktop|podman-machine)($|[-._ ])' })
    if ($SystemDefault -cin $candidates) { return $SystemDefault }
    if ('Ubuntu' -cin $candidates) { return 'Ubuntu' }
    [array]::Sort($candidates, [StringComparer]::OrdinalIgnoreCase)
    $candidates | Where-Object { $_ -match '^(ubuntu|debian|fedora|opensuse|sles|kali|archlinux|alpine|oraclelinux|almalinux|rockylinux)($|[-._ 0-9])' } | Select-Object -First 1
}

function Get-LauncherEnvironment {
    $os = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
    $distros = @()
    $systemDefault = $null
    $root = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Lxss'
    if (Test-Path $root) {
        $defaultId = (Get-Item -LiteralPath $root).GetValue('DefaultDistribution')
        $distros = @(Get-ChildItem $root | ForEach-Object {
            $name = $_.GetValue('DistributionName')
            if ($_.GetValue('Version') -eq 2 -and $name -match '^[a-z0-9][a-z0-9._ -]{0,100}$') {
                if ($_.PSChildName -eq $defaultId) { $systemDefault = $name }
                $name
            }
        })
    }
    $settings = Get-LauncherSettings $LauncherSettings
    $selected = Select-LauncherDistribution $distros $systemDefault $settings
    $pkg = Get-AppxPackage -Name Local.WslTrio -ErrorAction Stop
    $build = [int]$os.CurrentBuildNumber
    $platform = $build -ge 22000 -and $os.InstallationType -eq 'Client' -and $env:PROCESSOR_ARCHITECTURE -eq 'AMD64'
    $terminal = Test-Path "$env:LOCALAPPDATA\Microsoft\WindowsApps\wt.exe"
    $hasWsl = Test-Path "$env:SystemRoot\System32\wsl.exe"
    [pscustomobject]@{
        windowsBuild=$build; windows11x64=$platform; terminalAlias=$terminal; wsl=$hasWsl
        distributions=$distros; systemDefault=$systemDefault; selected=$selected; settings=$settings
        installed=[bool]$pkg; version=[string]$pkg.Version; packageStatus=[string]$pkg.Status
        expectedIdentity=(!$pkg -or $pkg.PackageFamilyName -eq $LauncherFamily)
        ready=($platform -and $terminal -and $hasWsl -and $distros.Count -gt 0 -and
            ($settings.state -eq 'absent' -or $selected -in $distros))
    }
}

function Find-LauncherTools([string]$Distribution) {
    if ($Distribution -notmatch '^[a-z0-9][a-z0-9._ -]{0,100}$') { throw 'Invalid distribution name.' }
    # Only probe names in the fixed preset list, never commands from a JSON file.
    $script = 'export PATH=~/.local/bin:~/.qoder/entry:$PATH; for x in codex claude agy opencode qoder dsh copilot bash; do type -P $x >/dev/null && echo FOUND-$x; done'
    $info = New-Object Diagnostics.ProcessStartInfo
    $info.FileName = "$env:SystemRoot\System32\wsl.exe"
    $info.WorkingDirectory = "$env:SystemRoot\System32"
    $arg = if ($Distribution.Contains(' ')) { '"' + $Distribution + '"' } else { $Distribution }
    $info.Arguments = '-d ' + $arg + ' --cd ~ --exec /bin/bash -lc "' + $script + '"'
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardOutput = $info.RedirectStandardError = $true
    $p = [Diagnostics.Process]::Start($info)
    try {
        $stdout = $p.StandardOutput.ReadToEndAsync()
        $stderr = $p.StandardError.ReadToEndAsync()
        if (!$p.WaitForExit(15000)) { $p.Kill(); throw 'WSL timed out.' }
        if (!$stdout.Wait(2000) -or $p.ExitCode -ne 0) { throw 'WSL probe failed.' }
        $lines = $stdout.Result -split '\r?\n'
        if ('FOUND-bash' -notin $lines) { throw 'Bash not detected.' }
        foreach ($id in $LauncherIds) {
            if ($id -eq 'wsl' -or "FOUND-$id" -in $lines) { $id }
        }
    } finally { $p.Dispose() }
}

function Get-LauncherMenu {
    $pkg = Get-AppxPackage -Name Local.WslTrio
    $types = @()
    $binary = $false
    if ($pkg -and $pkg.PackageFamilyName -eq $LauncherFamily) {
        $xml = Get-AppxPackageManifest $pkg
        $binary = (Test-Path -LiteralPath (Join-Path $pkg.InstallLocation 'Trio.dll')) -and
                  (Test-Path -LiteralPath (Join-Path $pkg.InstallLocation 'Trio.exe'))
        $class = $xml.SelectNodes("//*[local-name()='SurrogateServer']/*[local-name()='Class']") |
            Where-Object { $_.Path -eq 'Trio.dll' -and $_.Id -eq $LauncherId.Trim('{}') }
        if ($class) {
            foreach ($item in $xml.SelectNodes("//*[local-name()='FileExplorerContextMenus']/*[local-name()='ItemType']")) {
                if ($item.Verb.Clsid -eq $LauncherId.Trim('{}')) { $types += $item.Type }
            }
        }
    }
    $blocks = @()
    foreach ($scope in 'HKCU','HKLM') {
        $path = $scope + ':\Software\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked'
        if ((Test-Path -LiteralPath $path) -and ((Get-Item -LiteralPath $path).GetValueNames() -contains $LauncherId)) {
            $blocks += $scope
        }
    }
    $manager = 'HKLM:\SOFTWARE\PCManager\RCMManagement'
    [pscustomobject]@{
        folder=('Directory' -in $types); background=('Directory\Background' -in $types)
        filesPresent=$binary; blockedScopes=$blocks
        pcManagerRecord=((Test-Path $manager) -and ((Get-Item $manager).GetValueNames() -contains $LauncherId))
        explorerClick='notTested'
    }
}

function Get-LauncherReport([switch]$ProbeTools,[string]$ExpectedVersion) {
    $envInfo = Get-LauncherEnvironment
    $menu = Get-LauncherMenu
    $issues = @()
    $tools = @()
    $checked = $false
    if (!$envInfo.windows11x64) { $issues += 'unsupportedPlatform' }
    if (!$envInfo.terminalAlias) { $issues += 'terminalAliasMissing' }
    if (!$envInfo.wsl -or !$envInfo.distributions.Count) { $issues += 'wsl2Missing' }
    elseif (!$envInfo.selected -and $envInfo.settings.state -eq 'absent') { $issues += 'selectDistribution' }
    elseif ($envInfo.selected -notin $envInfo.distributions) { $issues += 'distributionMissing' }
    if (!$envInfo.installed) { $issues += 'notInstalled' }
    elseif (!$envInfo.expectedIdentity) { $issues += 'unexpectedIdentity' }
    else {
        if ($envInfo.packageStatus -ne 'Ok') { $issues += 'packageUnhealthy' }
        if ($ExpectedVersion -and [version]$envInfo.version -ne [version]$ExpectedVersion) { $issues += 'versionMismatch' }
        if (!$menu.folder -or !$menu.background -or !$menu.filesPresent) { $issues += 'registrationIncomplete' }
    }
    if ($menu.blockedScopes.Count) { $issues += 'menuBlocked' }
    $settings = $envInfo.settings
    if ($settings.state -eq 'unreadable') { $issues += 'checkSettings' }
    if ($settings.state -eq 'present') {
        if (!$settings.menu) { $issues += 'menuDisabled' }
        if (!$settings.enabled.Count) { $issues += 'noEnabledTabs' }
    }
    if ($ProbeTools -and $envInfo.settings.state -ne 'unreadable' -and $envInfo.wsl -and $envInfo.selected -in $envInfo.distributions) {
        try {
            $tools = @(Find-LauncherTools $envInfo.selected)
            $checked = $true
        } catch { $issues += 'probeFailed' }
    }
    $missing = @()
    if ($checked -and $envInfo.installed) {
        $wanted = if ($settings.state -eq 'present') { $settings.enabled } elseif ($settings.state -eq 'absent') { 'codex','claude','agy' }
        $missing = @($wanted | Where-Object { $_ -and $_ -ne 'custom' -and $_ -notin $tools })
        if ($missing.Count) { $issues += 'enabledToolsMissing' }
    }
    [pscustomobject]@{schema=1; environment=$envInfo; menu=$menu; toolsChecked=$checked; tools=$tools
        missing=$missing; issues=$issues; registrationChecksPassed=($issues.Count -eq 0)}
}
