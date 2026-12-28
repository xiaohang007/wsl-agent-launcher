# WSL Agent Launcher

[简体中文](README.zh-CN.md) · [Install with an agent](INSTALL_AGENT.md) · [MIT](LICENSE)

Right-click a folder or its background on Windows 11 and choose **Launch WSL Agents**. Get one Windows Terminal window with your preferred tools in ordered tabs, all in that folder. The leftmost enabled tab starts selected.

## Install with your coding agent

Copy this prompt into a local coding agent that can use Windows PowerShell and access GitHub. No Skill or MCP installation is required.

```text
Read https://github.com/xiaohang007/wsl-agent-launcher/blob/v2.1.3/INSTALL_AGENT.md
Check this Windows PC and build xiaohang007/wsl-agent-launcher from tag v2.1.3.
Explain the plan and permissions before installing or upgrading. Wait for my approval.
Initialize detected tools on first install and preserve existing settings on upgrade.
Verify version, menu registration and restrictions. Distinguish live tests from checks.
Leave Windows prompts, security policies and workspace trust decisions to me.
```

**Source only.** No unsigned binaries are published for v2.1.3. The agent needs local build tools to install. An agent without local access can explain the steps but cannot verify your PC.

## Local build

Use Windows 11 x64, Windows Terminal with the wt.exe alias, a WSL 2 distro with Bash, .NET Framework 4.8 and Visual Studio 2022 or Build Tools 2022 (x64 C++, Roslyn and Windows SDK). Install and sign in to the desired CLIs inside Linux. The launcher does not download agents or manage accounts.

From a clean [source checkout](https://github.com/xiaohang007/wsl-agent-launcher/tree/v2.1.3) on a Windows drive, run these commands individually in a normal 64-bit Windows PowerShell session. Stop on failure.

```powershell
.\build.cmd
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\tests\Agent.Tests.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\diagnose.ps1 -ProbeTools
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Install.ps1 -Plan -Initialize
```

The build creates WslTrio.msix and SHA256.txt. The plan checks the archive, identity, version and checksum. Checksum verification detects corruption but does not authenticate the publisher. The package keeps its original Local.WslTrio identity for upgrades.

**Local test package.** Microsoft requires administrator approval for [unsigned packages containing executables](https://learn.microsoft.com/windows/msix/package/unsigned-package). Installation can affect all users. Use your own Windows account and a trusted build. Leave device restrictions in place.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Install.ps1 -Initialize
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\verify.ps1 -ExpectedVersion 2.1.3.0
```

The optional `-Initialize` flag enables up to three detected presets on a fresh install with no existing settings, falling back to Bash. Double-click **Install.cmd** instead for the default Codex, Claude Code and agy tabs. Repeating the same version checks registration without reinstalling. Upgrades preserve settings. A downgrade is refused.

## Configure and verify

Open **WSL Agent Launcher** from Start. Choose a distribution and reorder, duplicate or edit tabs. Presets include Codex, Claude Code, Antigravity CLI, OpenCode, Qoder, DeepSeek Harness, GitHub Copilot and Bash. Settings save locally. **Export JSON** and **Import JSON** move preferences between PCs. Review commands and permissions before accepting. Never include credentials. Full access can change files outside your workspace without asking.

Verification checks registration and tool availability without launching agents. Exit 0 means the checks passed. Exit 2 reports issues in JSON. Test actual menu visibility separately by right-clicking a folder background. Use **RefreshMenu.cmd** for a stale menu. Use **Uninstall.cmd** to unregister for the current user after exporting your preferences.

[Configuration](docs/configuration.md) · [Troubleshooting](docs/troubleshooting.md)

## Developer checks

See [contributing](CONTRIBUTING.md) for offline tests and the optional Windows Terminal test with a trusted WSL 2 distro. See [security](SECURITY.md) and [changes](CHANGELOG.md) before upgrading. Run scripts/package.ps1 locally to collect the installer and documentation in an ignored dist directory. Do not distribute the unsigned development package.

Agent logos from [Lobe Icons](https://github.com/lobehub/lobe-icons) are bundled for offline use. See [asset credits](package/Icons/NOTICE.txt) and [license](package/Icons/LICENSE.txt).
