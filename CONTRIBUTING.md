# Contributing

## Build and verify

Use a clean checkout on a local Windows drive. Install Visual Studio 2022 or Build Tools 2022 with x64 MSVC, Roslyn, Windows SDK including C++/WinRT, and .NET Framework 4.8. Run each command in a normal Windows command prompt and stop on failure.

```bat
build.cmd
CoreTest.exe
Probe.exe --test-options
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File tests\Agent.Tests.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File Install.ps1 -VerifyOnly
```

These checks need no WSL session, package registration or real agent. The PowerShell test replaces the registration call with a harmless check. Add intentional MSIX files to package.map and keep third-party attribution with assets.

The build produces WslTrio.msix and SHA256.txt. To collect the package and documentation locally, run `powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File scripts\package.ps1`. Keep the unsigned archive in the ignored dist directory. See the [installation guide](INSTALL_AGENT.md) for planning, installation, and verification.

## Desktop tests

Run `ShortcutTest.exe --test` in a foreground console to check hotkey availability. For an interactive check, turn off the installed shortcut, run `ShortcutTest.exe --listen`, and switch to Explorer. Open two tabs pointing to different local folders, select one, and press Ctrl+Alt+G. The probe prints the active directory and exits without launching any commands. Repeat on the other tab. Verify the key is released outside Explorer and restore the original setting after testing.

For interactive testing use a trusted WSL 2 distribution with Bash, wslpath and coreutils. Run the following in a logged-in Windows desktop session with Windows Terminal. Replace Debian with your distro or omit the parameter to use the configured selection.

```bat
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File Test.ps1 -Distribution Debian
```

The probe checks one window, tab order, three working directories and first-tab selection. Login scripts may run. The temporary commands only write directory markers and sleep.

For manual installation tests use a dedicated machine with permission. Check both a selected folder and the blank background in a newly opened folder. Reorder two tabs, disable the original first tab and verify focus. Cancel an import and check the saved settings. Verify upgrades preserve settings and uninstall removes the registration.

Submit focused changes with test results. Keep exports, local paths, binaries and credentials out of Git. Describe any desktop tests you skipped.
