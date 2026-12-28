$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\Install.ps1" -VerifyOnly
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
    & "$PSScriptRoot\Probe.exe" $folder
    if ($LASTEXITCODE) { throw 'COM probe failed' }
    [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
    $expected = (& wsl.exe -d Ubuntu --exec /usr/bin/wslpath -u $folder)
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
        if ((Get-Content -LiteralPath $file -Encoding UTF8) -cne $expected) { throw "Directory mismatch in $tool" }
    }
    Write-Host 'PASS: one new window, Codex / Claude / agy in order, three matching paths.'
} finally {
    foreach ($tool in 'Codex','Claude','agy') { [IO.File]::Delete("$folder\.test-$tool") }
    [IO.Directory]::Delete($folder)
}
