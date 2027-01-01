using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Launcher {
internal sealed partial class App {
    const string ShortcutPrefix=@"Local\WSLAgentLauncher.Shortcut.";
    bool changingShortcut;

    static bool ShortcutRunning() {
        if(!EventWaitHandle.TryOpenExisting(ShortcutPrefix+"Ready",out var ready)) return false;
        using(ready) return ready.WaitOne(0);
    }
    static Process ShortcutProcess(string args) {
        string exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Shortcut.exe");
        return Process.Start(new ProcessStartInfo(exe,args){
            UseShellExecute=false,WorkingDirectory=Environment.SystemDirectory
        });
    }
    static int ConfigureStartup(bool enable) {
        using(var p=ShortcutProcess(enable?"--enable":"--disable")) {
            if(!p.WaitForExit(10000)) {p.Kill();return 2;}
            return p.ExitCode;
        }
    }
    static int ChangeShortcut(bool enable) {
        int result=ConfigureStartup(enable);
        if(result!=0) return result;
        if(!enable) {
            if(EventWaitHandle.TryOpenExisting(ShortcutPrefix+"Stop",out var stop))
                using(stop) stop.Set();
            return SpinWait.SpinUntil(()=>!ShortcutRunning(),3000)?0:2;
        }
        bool started=false;
        try {
            using(var p=ShortcutProcess("")) {
                SpinWait.SpinUntil(()=>ShortcutRunning() || p.HasExited,5000);
                started=ShortcutRunning();
                if(!started && !p.HasExited) p.Kill();
                return started?0:2;
            }
        } finally { if(!started) ConfigureStartup(false); }
    }
    async void ToggleShortcut() {
        if(changingShortcut) return;
        bool enable=!ShortcutRunning();
        if(enable && !Confirm(T(
            "开启 Ctrl+Alt+G？登录 Windows 后会在后台运行快捷键助手。在资源管理器中按下快捷键会立即运行已启用的命令，包括自定义命令和完全访问权限。请仅在可信目录使用。",
            "Enable Ctrl+Alt+G? A helper will run at Windows sign-in. In Explorer the shortcut immediately runs enabled tabs, including custom commands and full access. Use trusted folders only.")))return;
        changingShortcut=true;
        Draw();
        try {
            int code=await Task.Run(()=>ChangeShortcut(enable));
            if(code!=0) MessageBox.Show(this,code==3?
                T("Ctrl+Alt+G 已被占用。请检查其他应用的快捷键。","Ctrl+Alt+G is already registered by another app."):
                code==4?T("请在 Windows 设置 → 应用 → 启动中允许 WSL Agent Launcher 启动。","Allow WSL Agent Launcher under Windows Settings → Apps → Startup."):
                T("快捷键设置失败，请检查应用安装和启动权限。","Could not update the shortcut. Check the installation and startup permissions."),TitleText);
        } finally { changingShortcut=false; Draw(); }
    }
}
}
