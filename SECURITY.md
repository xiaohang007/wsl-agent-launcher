# Security

Use the latest reviewed source tag. Build from a clean, trusted Windows directory. The local SHA-256 file detects changes relative to that build. Anyone able to replace both files can replace the recorded hash too.

Run setup as a normal user. Registration requires same-account UAC approval for the [unsigned executable package](https://learn.microsoft.com/windows/msix/package/unsigned-package). If organizational policy blocks installation, contact your administrator. Do not disable protection or accept another user's credentials.

Treat folders, Linux startup files and custom commands as code. Use standard permissions unless you understand the agent's access. Even a tool scan can run login scripts. Review every imported command, including disabled tabs. Settings, exports and recovery backups are plaintext. Secret checks are heuristic. Reference credentials through environment variables.

## Reporting a concern

If GitHub offers private reporting under Security, use it. Otherwise open a redacted issue asking the maintainer for a private channel. Include the affected tag and component. Keep sensitive details, paths, configuration files and credentials out of public issues.

请使用可信源码，在普通权限下构建。安装时由本人确认 UAC。请检查导入命令和发行版登录脚本，并妥善保管明文备份。如需报告安全问题，请优先私下联系维护者。公开问题只写版本、组件和联系请求。
