$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\CheckMenu.ps1"
if (!('TrioRefresh' -as [type])) {
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class TrioRefresh {
    [DllImport("shell32.dll")]
    public static extern void SHChangeNotify(int id, int flags, IntPtr a, IntPtr b);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)]
    public static extern IntPtr SendMessageTimeout(IntPtr hwnd, int msg, IntPtr w, string l,
        int flags, int timeout, out IntPtr result);
    [DllImport("user32.dll")]
    public static extern IntPtr GetShellWindow();
}
'@
}
# Notify the desktop and each existing Explorer window. No registry writes.
$handles = @([TrioRefresh]::GetShellWindow())
$shell = New-Object -ComObject Shell.Application
foreach ($window in $shell.Windows()) {
    if ($window.FullName -ieq "$env:windir\explorer.exe") { $handles += [intptr]$window.HWND }
}
[TrioRefresh]::SHChangeNotify(0x08000000,0,[intptr]0,[intptr]0)
$result = [intptr]::Zero
foreach ($handle in ($handles | Select-Object -Unique)) {
    if ($handle -eq [intptr]::Zero) { continue }
    foreach ($section in 'Software\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked','ShellState','Policy') {
        [void][TrioRefresh]::SendMessageTimeout($handle,26,[intptr]0,$section,2,600,[ref]$result)
    }
}
Write-Host 'Refresh requested. Close the context menu and right-click the folder background again.'
