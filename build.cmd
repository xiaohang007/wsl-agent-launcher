@echo off
setlocal
cd /d "%~dp0"
call toolchain.cmd || exit /b 1
call "%vsroot%\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
set "libs=shell32.lib shlwapi.lib crypt32.lib ole32.lib windowsapp.lib runtimeobject.lib user32.lib uuid.lib"
set "flags=/nologo /utf-8 /MT /EHsc /std:c++17 /O2 /guard:cf /permissive-"
cl %flags% Shortcut.cpp /Fe:package\Shortcut.exe /link /SUBSYSTEM:WINDOWS %libs% oleaut32.lib || exit /b 1
cl %flags% /DSHORTCUT_TEST Shortcut.cpp /Fe:ShortcutTest.exe /link %libs% oleaut32.lib || exit /b 1
cl %flags% /LD Trio.cpp /Fe:package\Trio.dll /link /IMPLIB:Trio.lib /DEF:Trio.def %libs% || exit /b 1
cl %flags% /DTRIO_TEST Trio.cpp /Fe:Probe.exe /link %libs% || exit /b 1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File assets.ps1 || exit /b 1
call compile.cmd test || exit /b 1
call compile.cmd || exit /b 1
makeappx pack /o /f package.map /p WslTrio.msix || exit /b 1
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; (Get-FileHash WslTrio.msix).Hash | Set-Content -Encoding ASCII SHA256.txt"
