# WSL Agent Launcher

[简体中文](README.md) · English

**[Download for Windows 11 x64](https://github.com/xiaohang007/wsl-agent-launcher/releases/download/v2.2.1/WSL-Agent-Launcher-2.2.1-x64-Personal.zip)** · [v2.2.1 preview](https://github.com/xiaohang007/wsl-agent-launcher/releases/tag/v2.2.1) · [SHA256](https://github.com/xiaohang007/wsl-agent-launcher/releases/download/v2.2.1/WSL-Agent-Launcher-2.2.1-x64-Personal.zip.sha256)

Right-click a folder or the blank space inside it on Windows 11 and choose **Launch WSL Agents**. Windows Terminal opens one new window with a tab for each tool. All tabs start in that folder, with the leftmost tab selected.

**Open settings** by pressing `Win`, searching for `WSL Agent Launcher`, and pressing Enter.

**Optional shortcut** Enable `Ctrl+Alt+G` in settings to launch from the active File Explorer tab. The helper is off by default. Once enabled, it starts at Windows sign-in and works independently of the context menu. Use it only in trusted folders because it runs enabled commands immediately.

**Tray icon** When the shortcut is on, look for the launcher icon in the taskbar notification area or under `^`. Double-click it to open or restore settings. Right-click to exit until next sign-in. Turn the shortcut off in settings to disable automatic startup.

<table>
  <tr>
    <th width="33%">1. Right-click inside a folder</th>
    <th width="67%">2. One window, three tabs</th>
  </tr>
  <tr>
    <td><img src="docs/screenshots/context-menu.png" width="100%" alt="Launch WSL Agents highlighted in the Windows 11 context menu"></td>
    <td><img src="docs/screenshots/terminal.png" width="100%" alt="Windows Terminal showing Codex, Claude and agy with Codex selected"></td>
  </tr>
</table>

The screenshots show a personal setup with full access enabled. New installations use standard permissions.

## Install or upgrade

You need Windows 11 x64, Windows Terminal, and a WSL 2 distribution with Bash. Install your command-line tools inside WSL and sign in as needed.

Download the ZIP above, verify its SHA256, extract all files and double-click **Install.cmd**. No compiler is required. Fresh installs default to Codex, Claude and agy. Upgrades preserve your settings.

First use prefers the system default WSL 2 distribution and skips WSL-Rescue and Docker Desktop during automatic selection. **If a prior version saved the wrong distribution**, open WSL Agent Launcher from Start and select the distribution containing your tools.

The locally built [MSIX is unsigned](https://learn.microsoft.com/windows/msix/package/unsigned-package). Installation requires administrator approval from your current Windows account and may affect other users on this PC.

<details>
<summary>Optional build from source with a coding assistant</summary>

Copy this prompt into a coding assistant that can access GitHub and Windows PowerShell on your PC. No additional Skill is required.

```text
Read https://github.com/xiaohang007/wsl-agent-launcher/blob/v2.2.1/INSTALL_AGENT.md
Check this PC and build xiaohang007/wsl-agent-launcher locally from tag v2.2.1.
List any missing tools. Explain the plan and permissions and wait for my approval before installing or upgrading.
Initialize detected tools on first install and preserve settings on upgrade.
Verify the version, menu registration and restrictions. Tell me whether you actually tested the context menu.
Leave Windows prompts and workspace trust decisions to me. Do not change security policies.
```

</details>

## Choose your tools

![Settings showing the tab preview, launch order, permissions and JSON controls](docs/screenshots/settings.png)

1. Press `Win`, search for **WSL Agent Launcher**, and open it. Select your WSL 2 distribution.
2. Enable the tabs you want and disable the rest. Drag the handles or use the arrows to reorder tabs. For example, enable only Codex and Claude Code and put your preferred tool first.
3. Select **Test launch** and choose a trusted folder. Changes save locally as you go. You can close settings and keep using the context menu.

Use **Add tab** to open another instance of a tool or enter a custom Bash command. Select the pencil to edit a tab’s name, color, or permissions.

Presets include Codex, Claude Code, Antigravity CLI (agy), OpenCode, Qoder, DeepSeek Harness, GitHub Copilot, and WSL Bash.

**Keep the default permissions when possible.** Full access may let tools change files outside your project without asking. Use it only in trusted folders.

## Common questions

**Missing context menu entry?** Open settings, enable **Explorer menu**, and select **Diagnose**. If no block appears, select **Refresh menu**, close the current menu, and right-click again. Contact your device administrator if a restriction is active. See [troubleshooting](docs/troubleshooting.md).

**Moving to another PC?** Select **Export JSON** on your old PC, copy the file, and select **Import JSON** on the new PC. Review the distribution, commands, and permissions before confirming. The file is plaintext. Keep passwords and keys out of commands. See [configuration](docs/configuration.md).

**Uninstalling?** Export your settings first, then double-click `Uninstall.cmd` in the local installer folder to remove the registration for your account.

[Changes](CHANGELOG.md) · [Security](SECURITY.md) · [MIT license](LICENSE) · [Icon credits and licensing](package/Icons/NOTICE.txt)
