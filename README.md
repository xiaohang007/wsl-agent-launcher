# WSL Trio

适用于本机 Windows 11 x64、Windows Terminal 和 WSL2 Ubuntu。右键文件夹或文件夹空白，点「启动 WSL 三联终端（高权限）」。设计为新版一级菜单，无需按 Shift。每次新开一个窗口，依次创建三个标签。

| 标签 | Ubuntu 内执行的命令 |
|---|---|
| Codex | `~/.local/bin/codex --sandbox=danger-full-access --ask-for-approval never` |
| Claude | `~/.local/bin/claude --dangerously-skip-permissions` |
| agy | `~/.local/bin/agy` |

**只在信任的文件夹使用。** Codex 关闭沙箱并跳过命令审批，Claude 跳过权限询问。它们可能改写用户可访问的 Linux 和 Windows 文件。菜单本身不会请求管理员身份运行 CLI。使用 Ubuntu 默认用户和 Bash 登录环境。目录支持 Windows 盘符、\\wsl.localhost\Ubuntu 和 \\wsl$\Ubuntu，不支持常规网络共享。三个进程都在同一目录操作，留意同时编辑同一文件的冲突。

## 安装与卸载

1. 使用本机构建目录或完整解压。检查 Install.cmd、Install.ps1 和 SHA256.txt。校验值可发现包损坏，不能代替发布者签名。
2. 双击 Install.cmd。脚本先校验包，再请求 UAC 确认，调用 Add-AppxPackage -AllowUnsigned。安装成功后，安装脚本会自动检查并刷新右键菜单。刷新不需要额外授权，不会关闭文件夹窗口、重启资源管理器或解除系统拦截。按[微软的未签名 MSIX 说明](https://learn.microsoft.com/windows/msix/package/unsigned-package)，含本机可执行文件的未签名包需要管理员权限，安装可能影响所有用户。只供本机测试。不要以其他用户的管理员账号安装。若系统策略禁止安装，请保留策略。
3. 如菜单没有显示，先双击 CheckMenu.cmd 核对两个菜单注册和用户级、系统级拦截记录。它只读取配置。若存在拦截，请联系设备管理员核实来源。没有拦截时，双击 RefreshMenu.cmd 通知资源管理器刷新，再重新右键空白处。此操作不会关闭窗口或修改注册表。双击 Uninstall.cmd 移除当前用户的注册。其他已注册的用户需单独移除。

脚本不添加证书，不修改全局脚本策略，不强制结束资源管理器。RemoteSigned 仅对本次 PowerShell 进程生效。已在本机实测安装及文件夹空白处的一级菜单，卸载尚未实测。

## 构建与验证

使用 Visual Studio 2022 Build Tools 的 x64 C++ 工具和 Windows SDK 运行 build.cmd。构建会覆盖本地 MSIX 和 SHA256.txt。在 Windows PowerShell 中运行以下命令检查包和窗口，测试版只执行 pwd 和短暂等待，不运行 AI 工具。

    powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Test.ps1

Probe.exe 从同一份 C++ 源码编译，直接通过 COM 类工厂调用文件夹命令。测试使用独立临时目录。正式包仅包含 DLL、空入口程序、清单和两张图标。右键路径编码后传入固定命令，禁用 Bash 分词和通配符展开。转换和进入目录成功后才调用 CLI。

## GitHub 调研

- [rightclick-cli](https://github.com/avencadigital/rightclick-cli) 提供多个 CLI 入口。
- [agentic-cli-toolkit](https://github.com/SyDRoX/agentic-cli-toolkit) 有多窗口和标签预设，未找到满足此流程的默认菜单。
- [open-in-code-cli](https://github.com/Yuerchu/open-in-code-cli/tree/c686a10415d92dd3983db5123add8315e5a38b87) 最接近。对该版本的安装、卸载和启动代码做了静态检查。安装脚本会提权、删除同名旧注册表项、信任本机自签证书并强制重启 Explorer。这些行为本身无法证明恶意。没有运行其脚本或使用其二进制文件。

未发现完全匹配的实现。独立实现使用微软的 [Explorer 扩展机制](https://learn.microsoft.com/windows/apps/desktop/modernize/integrate-packaged-app-with-file-explorer) 和 [Terminal 命令行](https://learn.microsoft.com/windows/terminal/command-line-arguments)。
