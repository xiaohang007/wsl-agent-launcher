# Troubleshooting / 故障诊断

Run scripts/diagnose.ps1 from 64-bit Windows PowerShell. Add -ProbeTools only when the selected WSL login environment is trusted. The probe does not run agent commands. scripts/verify.ps1 includes the probe. Exit 2 means one or more checks reported a problem. A script error is a separate failure.

| Issue | Action / 处理 |
|---|---|
| unsupportedPlatform | Use Windows 11 x64 and 64-bit PowerShell. 检查系统和 PowerShell 架构。 |
| terminalAliasMissing | Check Windows Terminal and the wt.exe execution alias. 检查终端安装和应用执行别名。 |
| selectDistribution | Open settings and choose a trusted WSL 2 distribution. 请在设置中手动选择可信的发行版。 |
| wsl2Missing / distributionMissing | Inspect wsl.exe -l -v and select an installed WSL 2 distro. 选择已安装的 WSL 2 发行版。 |
| notInstalled / versionMismatch | Verify the account and intended package. 检查 Windows 账号和目标版本。 |
| unexpectedIdentity / packageUnhealthy / registrationIncomplete | Stop and inspect AppX deployment logs and package source. 检查包来源、文件和应用部署日志。 |
| checkSettings | Open settings to review recovery options. 先在本机检查原文件，切勿上传。 |
| menuDisabled / noEnabledTabs | Check the menu toggle or enable a tab in Settings. 检查菜单开关和启用的标签。 |
| menuBlocked | HKCU applies to the user, HKLM to the machine. Review with the device administrator. 请联系设备管理员核实限制来源。 |
| probeFailed / enabledToolsMissing | Check Bash and PATH in the selected distro. Disable missing presets or install separately. 确认工具安装在所选 Linux 环境中。 |

The pcManagerRecord field means a management record exists. It does not identify the writer of a Windows restriction. A record can exist while the menu works. Do not remove registry entries or disable antivirus based on this signal.

电脑管家有记录不代表生效拦截，也不能证明是谁写入的。若未拦截但菜单消失，运行 RefreshMenu.cmd 后，在实际使用的资源管理器窗口重新右键文件夹空白处。刷新不会关闭文件夹或解除限制。

If no block is active, run RefreshMenu.cmd and try the original Explorer window. Confirm the folder background and selected-folder menus independently. A stale Explorer process can differ from a newly opened window. Registration checks never click a menu or start a real agent.

### Recover settings / 配置恢复

When settings fail validation, opening settings offers to back up the original beside settings.json and reset defaults with the Explorer menu off. Declining leaves the file intact. Check the selected distribution, permissions and tabs before enabling the menu again. Protect the .bak file like the original. For file access errors check permissions first.

配置格式或版本不受支持时，设置窗口会询问是否在原目录备份并重置。选择“否”保留原文件。选择“是”后，请核对发行版、权限和标签，再启用菜单。备份文件可能含有敏感信息。若只是文件访问失败，请先检查读写权限。
