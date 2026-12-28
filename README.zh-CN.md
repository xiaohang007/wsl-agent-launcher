# WSL Agent Launcher

[English](README.md) · [MIT](LICENSE) · [Agent 安装手册](INSTALL_AGENT.md)

## 复制给你的编程助手

```text
请阅读 https://github.com/xiaohang007/wsl-agent-launcher/blob/v2.1.3/INSTALL_AGENT.md
在这台 Windows 11 电脑上，从 xiaohang007/wsl-agent-launcher 的 v2.1.3 源码检查环境并本地构建。
先告诉我安装计划和权限影响，得到确认后安装或升级。首次安装按已检测的工具初始化，升级保留配置。
核对版本、右键菜单注册和拦截情况。没有实际点击验证时请明确说明，不要代替我确认系统提示或修改安全策略。
```

不需要安装 Skill、MCP 或注册新的账号。助手需要能访问仓库和本机 Windows PowerShell。**v2.1.3 只公开源码**，没有公开的未签名安装器。没有编译工具时，助手仍可检查环境并列出缺失项。

在 Windows 11 的文件夹空白处或文件夹上点右键，选择 **启动 WSL Agents**。Windows Terminal 会新开一个窗口，所有标签都进入你选择的目录。启动后默认选中最左侧的已启用标签。标签数量、顺序、命令和颜色由你决定。

## 开始使用

1. 准备 Windows 11 x64、Windows Terminal 和一个装有 Bash 的 WSL 2 发行版。请在 WSL 内安装并登录你需要的 CLI。启动器不负责下载工具或管理账号。
2. 按下文从源码构建，或解压自己信任的本机构建包。双击 Install.cmd。安装成功后会自动检查并刷新菜单，不强制关闭窗口。
3. 从开始菜单打开 **WSL Agent Launcher**，选择发行版。拖动左侧手柄或使用箭头排序，打开或关闭标签。铅笔按钮可编辑或删除，添加标签可以重复使用同一工具。所有更改自动保存在本机。
4. 用 **测试启动** 选择可信目录，或在资源管理器中直接点右键。退出设置不影响右键启动，无需常驻后台。

预设包含 Codex、Claude Code、Antigravity CLI、OpenCode、Qoder、DeepSeek Harness、GitHub Copilot 和普通 WSL Bash。预设只负责启动对应程序，检测到命令不代表已登录或版本兼容。未检测到的工具请先关闭，或通过自定义标签指定安装路径。支持本地盘符及所选发行版的 WSL 共享目录。实际可启动的标签数也受 Windows 命令行长度限制。

**仅在信任的目录启用完全访问。** 初次安装默认使用各工具的常规权限。1.x 升级时可以选择保留原来的 Codex、Claude 完全访问权限和 agy 默认权限。完全访问可能允许工具在没有操作确认的情况下修改项目之外的文件。各 CLI 的目录信任提示仍由工具控制。

## 本地 JSON 迁移

- 旧电脑点 **导出 JSON**，将文件复制到新电脑后点 **导入 JSON**。配置包含语言、发行版、菜单开关和有序标签列表。没有云同步或账户系统。
- 在预览中确认目标发行版、标签和完整命令。找不到原发行版时会提示替代项，缺失的预设工具保留但关闭。确认导入后替换当前配置，取消不会更改设置。
- 自定义命令是可执行的 Bash 代码。导入不会运行这些命令，启动标签时才会执行。含自定义命令或完全访问权限的导入必须额外勾选确认。
- JSON 是明文。程序不读取工具的凭据文件，但会保存你输入的命令。不要填写令牌或密码，使用环境变量并在分享前检查导出文件。内置检测无法识别所有密钥。
- **恢复默认** 会移除自定义标签，重置权限、菜单和语言，保留当前发行版。建议操作前导出配置。诊断窗口会列出运行中的应用使用的配置路径。

## 构建、测试和卸载

下载 [v2.1.3 源码](https://github.com/xiaohang007/wsl-agent-launcher/archive/refs/tags/v2.1.3.zip)，解压至 Windows 本地磁盘的全新目录。使用 Visual Studio 2022 或 Build Tools 2022，包含 x64 C++、MSVC、Roslyn、Windows SDK 以及系统 .NET Framework 4.8。源码使用 WPF 和 C++。在仓库根目录的 Windows 命令提示符运行以下命令。

```bat
build.cmd
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File tests\Agent.Tests.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File Install.ps1 -Plan -Initialize
```

计划输出中 install 表示首次安装，upgrade 表示升级，verify 表示已安装同版本。首次安装如需要自动选择最多三个本机已有工具，可从普通用户窗口执行下面的命令。双击 Install.cmd 则沿用原来的默认标签。两种方式都保留已有配置。

```bat
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File Install.ps1 -Initialize
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File scripts\verify.ps1 -ExpectedVersion 2.1.3.0
```

验证返回 0 表示自动检查通过，2 表示报告中列出了问题。实际右键可见性需要单独验证。详见[诊断说明](docs/troubleshooting.md)和[配置迁移](docs/configuration.md)。

以下为可选的开发测试。另见[贡献指南](CONTRIBUTING.md)、[安全说明](SECURITY.md)和[更新记录](CHANGELOG.md)。

```bat
CoreTest.exe
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File Test.ps1
```

build.cmd 生成 WslTrio.msix、SHA256.txt 以及测试程序。CoreTest.exe 单独运行无需 WSL。Test.ps1 需要 Windows Terminal 和带 Bash 的可信 WSL 2 发行版，可用 -Distribution 指定。它会启动临时标签并检查目录和焦点，不执行真实 AI 任务。仅在本地测试时运行这些测试文件。

开发包沿用 Local.WslTrio 身份，便于原地升级。当前是[未签名 MSIX](https://learn.microsoft.com/windows/msix/package/unsigned-package)，仅供本机测试。安装含可执行文件的未签名包需要管理员确认，可能影响所有用户。校验和仅用于发现损坏，不能替代可信签名。不要使用其他用户的管理员账号安装。Uninstall.cmd 移除当前用户的注册，卸载前请先导出配置。

如菜单缺失，先使用 **诊断** 或 CheckMenu.cmd 检查注册及用户、机器两级的扩展拦截记录。若被拦截，请联系设备管理员。没有拦截时可用 **刷新菜单** 或 RefreshMenu.cmd 后重新右键。程序不会自动解除拦截、添加证书或重启资源管理器。

工具图标来自 [Lobe Icons](https://github.com/lobehub/lobe-icons)，随应用打包，支持离线使用。详见[图标来源](package/Icons/NOTICE.txt)与[许可](package/Icons/LICENSE.txt)。
