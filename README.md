# WSL Agent Launcher

简体中文 · [English](README.en.md)

**[下载 Windows 11 x64 安装包](https://github.com/xiaohang007/wsl-agent-launcher/releases/download/v2.2.1/WSL-Agent-Launcher-2.2.1-x64-Personal.zip)** · [v2.2.1 预发布版](https://github.com/xiaohang007/wsl-agent-launcher/releases/tag/v2.2.1) · [SHA256](https://github.com/xiaohang007/wsl-agent-launcher/releases/download/v2.2.1/WSL-Agent-Launcher-2.2.1-x64-Personal.zip.sha256)

在 Windows 11 的文件夹空白处或文件夹图标上点右键，选择 **启动 WSL Agents**。Windows Terminal 会打开一个新窗口，每个工具占一个标签页，都在你选中的目录里启动。默认选中最左侧的标签页。

**打开设置**　按 `Win` 键，搜索 `WSL Agent Launcher`，按回车。

**快捷键（可选）**　在设置里开启 `Ctrl+Alt+G`，然后在资源管理器的当前标签页按下组合键即可启动。助手默认关闭，开启后随 Windows 登录运行。快捷键独立于右键菜单，会立即执行已启用的命令，请只在可信目录中使用。

**托盘图标**　开启快捷键后，右下角会显示启动器图标。找不到时点 `^` 查看隐藏图标。双击可打开或还原设置窗口，右键可退出助手，下次登录时自动恢复。要取消登录启动，请在设置里关闭快捷键。

<table>
  <tr>
    <th width="33%">① 在文件夹空白处右键</th>
    <th width="67%">② 一个窗口，三个标签页</th>
  </tr>
  <tr>
    <td><img src="docs/screenshots/context-menu.png" width="100%" alt="Windows 11 右键菜单中高亮的启动 WSL Agents"></td>
    <td><img src="docs/screenshots/terminal.png" width="100%" alt="Windows Terminal 中的 Codex、Claude 和 agy 标签，当前选中 Codex"></td>
  </tr>
</table>

截图中的「完全访问」是这台电脑的个人设置。首次安装使用默认权限。

## 安装或升级

需要 Windows 11 x64、Windows Terminal 和带 Bash 的 WSL 2 发行版。请先在 WSL 里安装所需的命令行工具，按需登录。

下载上方 ZIP，核对 SHA256 后完整解压，双击 **Install.cmd**。无需安装 Visual Studio。首次安装默认开启 Codex、Claude 和 agy，升级保留原配置。

首次使用优先选择系统默认的 WSL 2 发行版，自动选择时会跳过 WSL-Rescue 和 Docker Desktop。**如果旧版已保存了错误的发行版**，请按 Win 键打开 WSL Agent Launcher，在下拉框里选择安装了工具的发行版，例如 Ubuntu-22.04（系统默认）。

本地生成的 [MSIX 安装包未签名](https://learn.microsoft.com/windows/msix/package/unsigned-package)，需要用当前 Windows 账号确认管理员权限，安装可能影响本机其他用户。

<details>
<summary>可选：让编程助手从源码构建</summary>

把下面这段话复制给能访问 GitHub 和本机 Windows PowerShell 的编程助手，让它帮你检查环境并安装。无需额外安装 Skill。

```text
请阅读 https://github.com/xiaohang007/wsl-agent-launcher/blob/v2.2.1/INSTALL_AGENT.md
检查这台电脑的环境，从 xiaohang007/wsl-agent-launcher 的 v2.2.1 源码在本机构建。
如果缺少工具，请列出缺失项。安装或升级前，先说明计划和权限影响，等我确认。
首次安装按已检测的工具初始化，升级保留配置。核对版本、菜单注册和拦截情况。
请说明是否实际验证了右键菜单。系统提示和工作区信任由我确认，不要修改安全策略。
```

</details>

## 选择要启动的工具

![设置窗口中的启动预览、标签排序、权限开关和 JSON 导入导出](docs/screenshots/settings.png)

1. 按 `Win` 键，搜索并打开 **WSL Agent Launcher**，选择 WSL 2 发行版。
2. 打开想用的标签，关闭其他标签。拖动左侧手柄或使用箭头调整顺序。例如，只想用 Codex 和 Claude Code，就只开启这两个，把常用的放在最上面。
3. 点 **测试启动**，选择一个可信目录。设置会自动保存在本机，关闭设置窗口后仍可右键启动。

点 **添加标签** 可以重复添加同一工具，也可以填写自定义 Bash 命令。点击铅笔可修改名称、颜色和权限。

支持 Codex、Claude Code、Antigravity CLI（agy）、OpenCode、Qoder、DeepSeek Harness、GitHub Copilot 和普通 WSL Bash。

**建议保留默认权限。** 完全访问可能允许工具未经确认就修改项目外的文件。只在可信目录中使用。

## 常见问题

**右键菜单里找不到启动项？** 打开设置，确认 **右键菜单** 已开启，点 **诊断**。如果没有检测到拦截，点 **刷新菜单**，关掉当前菜单后重新右键。若显示系统拦截，请联系设备管理员。详见[排查指南](docs/troubleshooting.md)。

**换电脑怎么保留设置？** 在旧电脑点 **导出 JSON**，将文件复制到新电脑，点 **导入 JSON**。确认前请检查发行版、命令和权限。文件是明文，请勿在命令里写入密码或密钥。详见[配置与迁移](docs/configuration.md)。

**怎么卸载？** 先导出需要保留的设置，再双击本地安装目录中的 `Uninstall.cmd`，移除当前用户的注册。

[更新记录](CHANGELOG.md) · [安全说明](SECURITY.md) · [MIT 许可](LICENSE) · [图标来源与许可](package/Icons/NOTICE.txt)
