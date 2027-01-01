@echo off
setlocal
cd /d "%~dp0"
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
call toolchain.cmd || exit /b 1
set "opts=/nologo /utf8output /codepage:65001 /platform:x64 /optimize+ /r:System.Runtime.Serialization.dll /r:System.Xml.dll"
if "%1"=="test" (
  "%csc%" %opts% /out:CoreTest.exe Core.cs CoreTest.cs
  exit /b
)
"%csc%" %opts% /target:winexe /win32icon:package\Launcher.ico /out:package\Trio.exe /r:"%fx%\WPF\PresentationFramework.dll" /r:"%fx%\WPF\PresentationCore.dll" /r:"%fx%\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Windows.Forms.dll Core.cs AgentIcons.cs App.cs Transfers.cs Shortcut.cs
