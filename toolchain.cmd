@echo off
rem Use an installed VS 2022 edition with x64 C++ tools, including CI images.
set "vswhere=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%vswhere%" exit /b 1
set "vsroot="
pushd "%ProgramFiles(x86)%\Microsoft Visual Studio\Installer" || exit /b 1
for /f "tokens=*" %%i in ('vswhere.exe -latest -products * -version "[17.0,18.0)" -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath') do set "vsroot=%%i"
popd
if not defined vsroot exit /b 1
set "csc=%vsroot%\MSBuild\Current\Bin\Roslyn\csc.exe"
if not exist "%csc%" exit /b 1
