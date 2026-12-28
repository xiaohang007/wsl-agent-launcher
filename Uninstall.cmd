@echo off
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -Command "$ErrorActionPreference='Stop'; Get-AppxPackage -Name Local.WslTrio | Where-Object { $_.PackageFamilyName -eq 'Local.WslTrio_0sfp603nkzazp' } | Remove-AppxPackage; if(Get-AppxPackage Local.WslTrio){throw 'Package still present'}; Write-Host 'WSL Trio is no longer registered for this user.'"
pause
