function Get-LauncherPackage([string]$Directory) {
    $file = Join-Path $Directory 'WslTrio.msix'
    $hash = [IO.File]::ReadAllText((Join-Path $Directory 'SHA256.txt')).Trim()
    if ($hash -notmatch '^[0-9A-F]{64}$' -or (Get-FileHash -LiteralPath $file).Hash -ne $hash) {
        throw 'Package checksum mismatch. Obtain a fresh trusted copy or rebuild.'
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($file)
    try {
        $entry = $archive.GetEntry('AppxManifest.xml')
        if (!$entry -or $entry.Length -gt 256KB) { throw 'Invalid package manifest.' }
        $xml = New-Object xml
        $xml.XmlResolver = $null
        $stream = $entry.Open()
        try { $xml.Load($stream) } finally { $stream.Dispose() }
        $id = $xml.Package.Identity
        if ($id.Name -cne 'Local.WslTrio' -or $id.ProcessorArchitecture -ne 'x64' -or
            $id.Publisher -cne 'CN=WslTrio, OID.2.25.311729368913984317654407730594956997722=1' -or
            !$archive.GetEntry('Trio.exe') -or !$archive.GetEntry('Trio.dll')) { throw 'Unexpected package identity or files.' }
        [pscustomobject]@{path=$file; version=[version]$id.Version; hash=$hash}
    } finally { $archive.Dispose() }
}

function Get-LauncherPlan($EnvironmentInfo, [version]$Target) {
    if (!$EnvironmentInfo.expectedIdentity) { throw 'Unexpected installed package family.' }
    if (!$EnvironmentInfo.installed) { return 'install' }
    $before = [version]$EnvironmentInfo.version
    if ($before -gt $Target) { throw 'Refusing to downgrade an installed version.' }
    if ($before -eq $Target) { return 'verify' }
    return 'upgrade'
}

function New-LauncherDefaults([string]$Distribution, [string[]]$Tools, [string]$Path) {
    if (Test-Path -LiteralPath $Path) { return }
    if ('wsl' -notin $Tools) { throw 'Cannot initialize without Bash.' }
    $names = 'Codex','Claude Code','Antigravity CLI','OpenCode','Qoder','DeepSeek Harness','GitHub Copilot','WSL'
    $colors = '#387BE8','#DF744E','#8B62DA','#109986','#E18A30','#5061D8','#A256AD','#448098'
    $active = @($LauncherIds | Where-Object { $_ -ne 'wsl' -and $_ -in $Tools } | Select-Object -First 3)
    if (!$active.Count) { $active = @('wsl') }
    $agents = for ($i=0; $i -lt $LauncherIds.Count; $i++) {
        $id = $LauncherIds[$i]
        [ordered]@{id=$id; name=$names[$i]; enabled=($id -in $active); color=$colors[$i]; permission='default'}
    }
    $json = [ordered]@{language='auto';menu=$true;version=1;distribution=$Distribution;agents=@($agents)} |
        ConvertTo-Json -Depth 4 -Compress
    $dir = Split-Path -Parent $Path
    [void][IO.Directory]::CreateDirectory($dir)
    $temp = Join-Path $dir ([guid]::NewGuid().ToString()+'.tmp')
    try {
        [IO.File]::WriteAllText($temp,$json,[Text.UTF8Encoding]::new($false))
        # File.Move fails if another process created settings in the meantime.
        [IO.File]::Move($temp,$Path)
    } finally { if ([IO.File]::Exists($temp)) { [IO.File]::Delete($temp) } }
}
