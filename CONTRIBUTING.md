# Contributing

Build from a clean checkout on a Windows drive using the prerequisites in the README. In a normal Windows command prompt run

```bat
build.cmd
CoreTest.exe
Probe.exe --test-options
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File tests\Agent.Tests.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File Install.ps1 -VerifyOnly
```

These checks need no WSL session, package registration or real agent. The PowerShell test replaces the registration call with a harmless check. Add intentional MSIX files to package.map and keep third-party attribution with assets.

For interactive testing use a trusted WSL 2 distribution with Bash, wslpath and coreutils. Run the following in a logged-in Windows desktop session with Windows Terminal. Replace Debian with your distro or omit the parameter to use the configured selection.

```bat
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File Test.ps1 -Distribution Debian
```

The probe checks one window, tab order, three working directories and first-tab selection. Login scripts may run. The temporary commands only write directory markers and sleep.

For manual installation tests use a dedicated machine with permission. Check both a selected folder and the blank background in a newly opened folder. Reorder two tabs, disable the original first tab and verify focus. Cancel an import and check the saved settings. Verify upgrades preserve settings and uninstall removes the registration.

Submit focused changes with test results. Keep exports, local paths, binaries and credentials out of Git. Describe any desktop tests you skipped.
