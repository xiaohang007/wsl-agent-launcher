@echo off
setlocal
cd /d "%~dp0"
call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
set "libs=shell32.lib shlwapi.lib crypt32.lib ole32.lib runtimeobject.lib user32.lib uuid.lib"
set "flags=/nologo /utf-8 /MT /EHsc /std:c++17 /O2 /guard:cf"
cl %flags% /LD Trio.cpp /Fe:package\Trio.dll /link /IMPLIB:Trio.lib /DEF:Trio.def %libs% || exit /b 1
cl %flags% /DTRIO_TEST Trio.cpp /Fe:Probe.exe /link %libs% || exit /b 1
cl %flags% Stub.cpp /Fe:package\Trio.exe /link /subsystem:windows || exit /b 1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File assets.ps1 || exit /b 1
makeappx pack /o /d package /p WslTrio.msix || exit /b 1
powershell.exe -NoProfile -Command "(Get-FileHash WslTrio.msix).Hash | Set-Content -Encoding ASCII SHA256.txt"
