using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Launcher {
internal sealed partial class App {
    // Recovery is only offered by the settings UI. Shell activation must never reset settings.
    static Config NewSettings(bool saveChoice=false) {
        var c=Config.ForThisMachine();
        if(c.distribution!=null) return c;
        var names=Terminal.Distros(out var systemDefault);
        if(names.Length==0) throw new InvalidOperationException("No WSL 2 distribution / 未找到 WSL 2 发行版");
        var panel=new StackPanel{Margin=new Thickness(20)};
        var win=new Window{Title=TitleText,Content=panel,SizeToContent=SizeToContent.Height,Width=420,
            WindowStartupLocation=WindowStartupLocation.CenterScreen};
        panel.Children.Add(new TextBlock{Text=c.Chinese?"请选择可信的 WSL 2 发行版，确认后将启动工具检测。":
            "Select a trusted WSL 2 distribution to start tool detection.",TextWrapping=TextWrapping.Wrap});
        var pick=new ComboBox{ItemsSource=names.Select(n=>n==systemDefault?n+(c.Chinese?"（系统默认）":" (system default)"):n).ToArray(),
            Margin=new Thickness(0,12,0,12)};
        var ok=new Button{Content=c.Chinese?"确认选择":"Confirm selection",IsEnabled=false,Height=30};
        pick.SelectionChanged+=(s,e)=>ok.IsEnabled=pick.SelectedIndex>=0;
        ok.Click+=(s,e)=>win.DialogResult=true;
        panel.Children.Add(pick);panel.Children.Add(ok);
        if(win.ShowDialog()!=true) return null;
        c.distribution=names[pick.SelectedIndex];
        if(saveChoice)c.Write(Config.FileName);
        return c;
    }
    static Config ReadForSettings() {
        if (!File.Exists(Config.FileName)) return NewSettings(true);
        try { return Config.Read(Config.FileName); }
        catch (Exception ex) when (Config.IsInvalid(ex)) {
            bool zh=Config.Defaults().Chinese;
            var prompt=zh
                ? "无法读取设置。是否备份原文件并恢复默认设置？右键菜单将保持关闭，直到你重新启用。"
                : "Settings could not be read. Back up the file and reset to defaults? The menu will stay off until you enable it.";
            if (MessageBox.Show(prompt+"\n\n"+Config.FileName,TitleText,MessageBoxButton.YesNo,
                MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes) return null;
            var clean=NewSettings();
            if(clean==null)return null;
            clean.menu=false;
            string backup=clean.Recover(Config.FileName);
            MessageBox.Show((zh?"原文件已备份，请妥善保管。":"Keep the original backup private.")+"\n"+backup,TitleText);
            return clean;
        }
    }
    void Export(){
        if(cfg.agents.Any(a=>a.id=="custom") && !Confirm(T("导出文件包含所有自定义命令，请先确认没有密钥、令牌或密码。","Export includes all custom commands. Have you checked for passwords and tokens?")))return;
        var dlg=new SaveFileDialog{Filter="JSON (*.json)|*.json",FileName="WSL-Agent-Launcher.json",AddExtension=true};
        if(dlg.ShowDialog(this)==true){
            if(string.Equals(dlg.FileName,Config.FileName,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Choose another file / 请选择其他文件");
            cfg.Write(dlg.FileName); status.Text=T("已导出 JSON","JSON exported");
        }
    }
    async void Import(){
        var picker=new OpenFileDialog{Filter="JSON (*.json)|*.json"};
        if(picker.ShowDialog(this)!=true)return;
        Config candidate;
        try {candidate=Config.Read(picker.FileName);}
        catch(Exception ex) when(Config.IsInvalid(ex) || ex is IOException || ex is UnauthorizedAccessException){
            MessageBox.Show(this,T("配置无效或无法读取。当前设置未更改。","Invalid or unreadable configuration. Settings unchanged."),TitleText);
            return;
        }
        var distros=Terminal.Distros(out var systemDefault);
        string note="";
        if(!distros.Contains(candidate.distribution)){
            if(distros.Length==0)throw new InvalidOperationException(T("未找到 WSL 2 发行版","No WSL 2 distribution found"));
            note=candidate.distribution+" → ";
            candidate.distribution=distros.Contains(cfg.distribution)?cfg.distribution:Terminal.Preferred(distros,systemDefault);
            if(candidate.distribution==null) throw new InvalidOperationException(T("请先选择发行版","Select a distribution first"));
        }
        // No WSL process is started until the complete preview is accepted.
        var preview=new StringBuilder(note+candidate.distribution+"\n\n");
        foreach(var a in candidate.agents) {
            preview.AppendLine((a.enabled?"●  ":"○  ")+a.name+(a.permission=="full"?T("  · 完全访问","  · full access"):""));
            preview.AppendLine("    "+a.Run+"\n");
        }
        var dlg=Dialog(T("预览导入","Review import"),600,610);
        var root=new DockPanel{Margin=new Thickness(22)};
        var head=Text(T("确认后将启动所选 WSL 登录环境检测工具，缺失的预设将关闭。","Import starts the WSL login shell to check tools. Missing presets will be disabled."),14,ink,true);
        head.TextWrapping=TextWrapping.Wrap;
        DockIt(root,head,Dock.Top,12);
        var apply=Btn(T("确认导入","Import"),()=>dlg.DialogResult=true,true);
        var actions=H(Btn(T("取消","Cancel"),()=>dlg.Close()),apply); actions.HorizontalAlignment=HorizontalAlignment.Right;
        DockIt(root,actions,Dock.Bottom,14);
        if(candidate.agents.Any(a=>a.permission=="full"||a.id=="custom")){
            var accept=new CheckBox{Content=T("我已检查并信任上面的自定义命令及完全访问权限","I trust the listed commands and full-access settings"),Foreground=amber};
            apply.IsEnabled=false;accept.Click+=(s,e)=>apply.IsEnabled=accept.IsChecked==true;
            DockIt(root,accept,Dock.Bottom,12);
        }
        var view=Input(preview.ToString(),0);view.IsReadOnly=true;view.VerticalContentAlignment=VerticalAlignment.Top;view.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;view.TextWrapping=TextWrapping.Wrap;
        root.Children.Add(view);dlg.Content=root;
        if(dlg.ShowDialog()!=true) return;
        IsEnabled=false;
        HashSet<string> available;
        try { available=await Task.Run(()=>Terminal.Detect(candidate.distribution)); }
        catch(Exception) {
            MessageBox.Show(this,T("检测失败，未更改设置。请检查 WSL 和 Bash。","Probe failed. Check WSL and Bash. Settings unchanged."),TitleText);
            return;
        } finally { IsEnabled=true; Activate(); }
        if(!IsLoaded) return;
        var missing=candidate.agents.Where(a=>a.enabled && a.id!="custom" && !available.Contains(a.id)).ToList();
        if(missing.Count>0 && !Confirm(T("以下标签未检测到，将关闭。继续替换配置？","These tools were not found and will be disabled. Replace settings?")+"\n"+
            string.Join("\n",missing.Select(a=>a.name)))) return;
        foreach(var a in missing) a.enabled=false;
        ++generation;
        cfg=candidate;
        if(Save(true)){installed=available;scanError=null;Draw();}

    }
}
}
