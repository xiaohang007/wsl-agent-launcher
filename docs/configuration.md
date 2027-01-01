# Local configuration / 本地配置

**Ctrl+Alt+G (2.2.0+)** — Enable the shortcut in settings to start a helper now and at Windows sign-in. In File Explorer, open a trusted folder and press Ctrl+Alt+G. The active tab’s folder is used even if a file is selected. Virtual views such as This PC cannot launch. The shortcut uses your enabled commands and permissions immediately. Turn it off in settings to stop the helper. This device setting stays out of JSON exports.

**资源管理器快捷键（2.2.0 起）**　打开设置中的 Ctrl+Alt+G 开关，助手会立即运行并随 Windows 登录启动。打开可信文件夹后按 Ctrl+Alt+G，直接在当前标签页的目录执行已启用的命令和权限，无需选中文件。“此电脑”等虚拟位置无法启动。关闭此开关会停止助手。快捷键开关独立于右键菜单，不随 JSON 迁移。

**Tray (2.2.1+)** The helper shows a notification icon while running. Check the hidden icons menu if necessary. Double-click to open settings or right-click to exit until next sign-in. Turn the shortcut off in settings to disable sign-in startup.

**托盘（2.2.1 起）** 快捷键助手运行时，任务栏右下角会显示应用图标，也可能收在“显示隐藏的图标”（^）里。双击图标打开设置，右键可退出助手，下次登录恢复。要取消随登录启动，请在设置里关闭快捷键。

The settings window saves changes automatically. Open **WSL Agent Launcher** from Start. Select a WSL 2 distribution, enable tabs and drag their handles or use the arrows. Use the pencil to edit names, colors and permissions. A custom tab runs a Bash command. The launcher does not install agents or manage sign-ins.

在开始菜单打开 **WSL Agent Launcher**。选择发行版、启用标签、拖动排序，点击铅笔可编辑名称、颜色和权限。自定义命令由 Bash 执行。应用不安装第三方工具，也不管理它们的账号。

| Mode / 模式 | Behavior / 行为 |
|---|---|
| Install.cmd | Default tabs are Codex, Claude Code and agy. 默认三个标签，使用常规权限。 |
| Install.ps1 -Initialize | First install only. Select up to three detected presets in order, or Bash if none. 仅首次安装且没有配置时，按下方顺序选择最多三个检测到的工具。 |
| Upgrade / 升级 | Preserve settings. Version 1 can explicitly opt into legacy permissions. 保留已有配置，1.x 用户自行选择是否沿用旧权限。 |
| Import JSON / 导入 | Replace only after reviewing the preview. 核对预览后替换，未安装的预设工具会关闭。 |

Preset order / 预设顺序：Codex, Claude Code, Antigravity CLI, OpenCode, Qoder, DeepSeek Harness, GitHub Copilot, WSL Bash.

Export and import only local JSON. The format includes version, language, menu visibility, distribution and ordered agent entries. The running app shows its configuration path under **Diagnose**. Prefer the GUI for edits. After you accept the preview, detection starts a Bash login shell in the displayed distribution. Its startup files may run. Imported commands run only when you launch tabs. Detection failure or cancellation preserves existing settings.

只支持本地 JSON。用“导出 JSON”备份，再在新电脑用“导入 JSON”预览和恢复。不会自动同步，不要在自定义命令中写密钥。权限偏好和命令会以明文保存在文件中，分享前请检查。确认预览后会启动所示发行版的 Bash 登录环境，可能执行登录脚本。导入不会运行自定义命令。检测失败或取消时保留原配置。

**Safety** — full access can change files outside the project without asking. Custom commands can run arbitrary code. Use trusted folders and review imported settings. Tool-specific workspace trust prompts remain under the user's control.
