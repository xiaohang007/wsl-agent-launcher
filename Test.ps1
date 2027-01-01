param([string]$Distribution)
. "$PSScriptRoot\scripts\Launcher.ps1"
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\Install.ps1" -VerifyOnly
$info = Get-LauncherEnvironment
if (!$Distribution) { $Distribution = $info.selected }
if (!$Distribution -or $Distribution -cnotin $info.distributions) { throw 'Specify an installed WSL 2 distribution with -Distribution.' }
$previousDistro = $env:WSL_LAUNCHER_TEST_DISTRO
& "$PSScriptRoot\ShortcutTest.exe" --tray
if ($LASTEXITCODE) { throw "Notification area registration or recovery failed ($LASTEXITCODE)" }
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
$element = [Windows.Automation.AutomationElement]
$tree = [Windows.Automation.TreeScope]
$all = [Windows.Automation.Condition]::TrueCondition
$root = $element::RootElement
$prior = @($root.FindAll($tree::Children,$all).Current.NativeWindowHandle)
$name = 'Trio-' + [guid]::NewGuid() + ' ' + [char]0x6D4B + [char]0x8BD5 + ' & $(echo x); space'
$folder = [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot $name)).FullName
try {
    $env:WSL_LAUNCHER_TEST_DISTRO = $Distribution
    & "$PSScriptRoot\Probe.exe" $folder
    if ($LASTEXITCODE) { throw 'COM probe failed' }
    [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
    $expected = (& wsl.exe -d $Distribution --exec /usr/bin/wslpath -u $folder)
    for ($i=0;$i -lt 24;$i++) {
        Start-Sleep -Milliseconds 300
        $windows = @($root.FindAll($tree::Children,$all) | Where-Object {
            $_.Current.ClassName -eq 'CASCADIA_HOSTING_WINDOW_CLASS' -and
            $_.Current.NativeWindowHandle -notin $prior
        })
        if ($windows.Count -ne 1) { continue }
        $tabs = @($windows[0].FindAll($tree::Descendants,$all) | Where-Object {
            $_.Current.ControlType.ProgrammaticName -eq 'ControlType.TabItem'
        })
        if (($tabs.Current.Name -join ',') -eq 'Codex,Claude,agy') { $verified = $true; break }
    }
    if (!$verified) { throw 'Could not verify one window with three tabs' }
    foreach ($tool in 'Codex','Claude','agy') {
        $file = Join-Path $folder ".test-$tool"
        for ($i=0;$i -lt 60 -and !(Test-Path -LiteralPath $file);$i++) { Start-Sleep -Milliseconds 200 }
        $actual = Get-Content -LiteralPath $file -Encoding UTF8
        if ($actual -cne $expected) {
            # Explorer may normalize the spelling of Windows path components.
            # Check directory identity in WSL, including on case-sensitive volumes.
            & wsl.exe -d $Distribution --exec /usr/bin/test $actual -ef $expected
            if ($LASTEXITCODE) { throw "Directory mismatch in $tool" }
        }
    }
    # Check the actual selection without changing it via UI Automation.
    Start-Sleep -Milliseconds 400
    $selected = @($tabs | Where-Object {
        $_.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected
    })
    if ($selected.Count -ne 1 -or $selected[0].Current.Name -ne 'Codex') {
        throw "Expected the first tab to be active. Selected: $($selected.Current.Name -join ',')"
    }
    Write-Host 'PASS: one new window, three matching paths, Codex / Claude / agy in order, first tab active.'
} finally {
    $env:WSL_LAUNCHER_TEST_DISTRO = $previousDistro
    foreach ($tool in 'Codex','Claude','agy') { [IO.File]::Delete("$folder\.test-$tool") }
    [IO.Directory]::Delete($folder)
}
