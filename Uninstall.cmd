@echo off
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -Command "$ErrorActionPreference='Stop'; Get-AppxPackage -Name Local.WslTrio | Where-Object { $_.Publisher -like 'CN=WslTrio,*' } | Remove-AppxPackage; if(Get-AppxPackage Local.WslTrio){throw 'Package still present'}; Write-Host 'WSL Trio is no longer registered for this user.'"
pause
