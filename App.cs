using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Input;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Launcher {
internal sealed class App : Window {
    const string TitleText="WSL Agent Launcher";
    Config cfg;
    Config saved;
    HashSet<string> installed;
    string scanError;
    int generation;
    bool dark;
    string T(string zh,string en)=>cfg.Chinese?zh:en;
    static Brush B(string hex)=> (Brush)new BrushConverter().ConvertFromString(hex);
    Brush ink, muted, line, card, accent, tint, green, amber;
    StackPanel rows;
    ScrollViewer scroller;
    TextBlock status;
    double scroll;
    static readonly string clsid="{D53334D3-013F-4553-8FCB-9F88883037FA}";
    [DllImport("shell32.dll")] static extern void SHChangeNotify(int evt,int flags,IntPtr a,IntPtr b);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr hwnd,int msg,IntPtr w,string l,int flags,int timeout,out IntPtr result);
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    static bool Blocked(){
        foreach(var root in new[]{Registry.CurrentUser,Registry.LocalMachine})
            using(var k=root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked"))
                if(k!=null && k.GetValueNames().Contains(clsid,StringComparer.OrdinalIgnoreCase)) return true;
        return false;
    }
    static void Notify(){
        SHChangeNotify(0x08000000,0,IntPtr.Zero,IntPtr.Zero);
        IntPtr r;
        foreach(var section in new[]{@"Software\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked","ShellState","Policy"})
            SendMessageTimeout(GetShellWindow(),26,IntPtr.Zero,section,2,600,out r);
    }
    [STAThread] static int Main(string[] args) {
        try {
            bool exists=File.Exists(Config.FileName);
            var c=exists?Config.Read(Config.FileName):Config.Defaults();
            if(!exists && !Terminal.Distros().Contains(c.distribution))
                c.distribution=Terminal.Distros().FirstOrDefault()??"Ubuntu";
            if(args.Length==2 && args[0]=="--launch"){
                if(c.menu) Terminal.Launch(c,Encoding.UTF8.GetString(Convert.FromBase64String(args[1])));
                return 0;
            }
            if(args.Length==1 && args[0]=="--migrate"){
                if(!exists && MessageBox.Show(c.Chinese?"保留旧版三个标签及 Codex、Claude 的完全访问权限？选择“否”使用默认权限。":"Keep legacy tabs and full access for Codex and Claude? Choose No for standard permissions.",TitleText,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes)
                    Config.Defaults(true).Write(Config.FileName);
                return 0;
            }
            bool owner;
            using(var mutex=new System.Threading.Mutex(true,@"Local\WSLAgentLauncher.Settings",out owner)){
                if(!owner){MessageBox.Show(c.Chinese?"设置窗口已打开。":"Settings are already open.",TitleText);return 0;}
                var app=new Application();
                app.DispatcherUnhandledException+=(s,e)=>{MessageBox.Show(e.Exception.Message,TitleText);e.Handled=true;};
                app.Run(new App(c));
            }
            return 0;
        } catch(Exception e){MessageBox.Show(e.Message,TitleText,MessageBoxButton.OK,MessageBoxImage.Error);return 1;}
    }
    App(Config c) {
        cfg=c; saved=Clone(c);
        dark=(int)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1)==0;
        ink=B(dark?"#EDF1FA":"#19253C"); muted=B(dark?"#B1BDD2":"#5F6D84");
        card=B(dark?"#1C2434":"#FFFFFF"); line=B(dark?"#334058":"#DDE4EE");
        accent=B(dark?"#90B7FF":"#295BD7"); tint=B(dark?"#283B5D":"#EAF1FF");
        green=B(dark?"#70DEB7":"#08785C"); amber=B(dark?"#FFC180":"#A45412");
        Background=B(dark?"#121927":"#F4F7FB"); Foreground=ink;
        FontFamily=new FontFamily("Segoe UI Variable Text, Microsoft YaHei UI, Segoe UI");
        FontSize=13; Title=TitleText; Width=940; Height=Math.Min(832,SystemParameters.WorkArea.Height-12);
        MinWidth=790; MinHeight=540; WindowStartupLocation=WindowStartupLocation.CenterScreen;
        UseLayoutRounding=true;
        Icon=new BitmapImage(new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Small.png")));
        Resources.Add(typeof(Button),XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
          <Setter Property='Cursor' Value='Hand'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
            <Border Name='bg' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' Background='{TemplateBinding Background}' CornerRadius='7' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bg' Property='BorderBrush' Value='#6296EF'/></Trigger>
              <Trigger Property='IsPressed' Value='True'><Setter TargetName='bg' Property='Opacity' Value='0.72'/></Trigger>
              <Trigger Property='IsEnabled' Value='False'><Setter TargetName='bg' Property='Opacity' Value='0.45'/></Trigger>
            </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>"));
        Draw(); Loaded+=(s,e)=>Scan();
    }
    static Config Clone(Config c)=>new Config { language=c.language, distribution=c.distribution, menu=c.menu, agents=c.agents.Select(a=>a.Copy()).ToList() };
    TextBlock Text(string value,double size=13,Brush brush=null,bool bold=false){
        return new TextBlock{Text=value,FontSize=size,Foreground=brush??ink,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    }
    Button Btn(object label, Action action,bool primary=false,string tip=null){
        var b=new Button{Content=label,ToolTip=tip,Height=34,Margin=new Thickness(3,0,3,0),Padding=new Thickness(12,0,12,0),Background=primary?B("#295BD7"):card,Foreground=primary?Brushes.White:ink,BorderBrush=primary?B("#295BD7"):line,FontWeight=FontWeights.Medium,VerticalAlignment=VerticalAlignment.Center};
        if(action!=null)b.Click+=(s,e)=>action(); return b;
    }
    Button Glyph(string glyph,string label,Action act){
        var b=Btn(glyph,act,false,label); b.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        b.Width=30;b.Height=30;b.FontSize=14;b.Padding=new Thickness(0);b.Margin=new Thickness(1);b.BorderBrush=Brushes.Transparent;
        System.Windows.Automation.AutomationProperties.SetName(b,label);
        return b;
    }
    Button Switch(bool on,Action change,string tip){
        var knob=new Border{Height=14,Width=14,Background=on?Brushes.White:muted,CornerRadius=new CornerRadius(9),Margin=new Thickness(3),HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left};
        var b=Btn(new Border{Child=knob,Width=39,CornerRadius=new CornerRadius(11),Background=on?B("#3066E6"):line},change,false,tip);
        b.Padding=new Thickness(3); b.BorderBrush=Brushes.Transparent;
        System.Windows.Automation.AutomationProperties.SetName(b,tip+(on?" On":" Off"));
        return b;
    }
    static StackPanel H(params UIElement[] children){
        var s=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        foreach(var child in children)s.Children.Add(child);return s;
    }
    static DockPanel Pair(UIElement left,UIElement right){
        var d=new DockPanel(); DockPanel.SetDock(right,Dock.Right); d.Children.Add(right); d.Children.Add(left);return d;
    }
    Border Box(UIElement content,int pad=14){
        return new Border{Background=card,CornerRadius=new CornerRadius(12),BorderBrush=line,BorderThickness=new Thickness(1),Padding=new Thickness(pad),Child=content};
    }
    static void DockIt(DockPanel p,FrameworkElement v,Dock edge,int gap=0){
        DockPanel.SetDock(v,edge); v.Margin=new Thickness(0,edge==Dock.Bottom?gap:0,0,edge==Dock.Top?gap:0);p.Children.Add(v);
    }
    ComboBox Combo(IEnumerable<string> options,int selected,Action<int> changed){
        var c=new ComboBox{Height=33,MinWidth=118,Margin=new Thickness(5,0,3,0),Padding=new Thickness(8,5,5,3),ItemsSource=options.ToArray(),SelectedIndex=selected,VerticalContentAlignment=VerticalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        c.SelectionChanged+=(s,e)=>{if(c.SelectedIndex>=0)changed(c.SelectedIndex);};return c;
    }
    void Draw(){
        if(scroller!=null) scroll=scroller.VerticalOffset;
        var root=new DockPanel{Margin=new Thickness(25,19,25,18)};
        var brand=new Image{Source=Icon,Width=37,Height=37,Margin=new Thickness(0,0,12,0)};
        var langs=new[]{"auto","zh","en"};
        var language=Combo(new[]{T("跟随系统","System"),"简体中文","English"},Array.IndexOf(langs,cfg.language),i=>{cfg.language=langs[i];Save(true);});
        status=Text("✓  "+T("已自动保存","Auto-saved"),12,green);
        status.Margin=new Thickness(0,0,12,0);
        DockIt(root,Pair(H(brand,Text(TitleText,23,ink,true)),H(status,language)),Dock.Top,18);
        var distros=Terminal.Distros().Union(new[]{cfg.distribution}).ToArray();
        var distro=Combo(distros,Array.IndexOf(distros,cfg.distribution),i=>{cfg.distribution=distros[i];installed=null;Save();Scan();});
        distro.MaxWidth=166;
        var preview=new WrapPanel{VerticalAlignment=VerticalAlignment.Center};
        var active=cfg.agents.Where(a=>a.enabled).ToArray();
        foreach(var a in active){
            var dot=new Border{Background=B(a.color),Height=9,Width=9,CornerRadius=new CornerRadius(3),Margin=new Thickness(0,0,8,0)};
            var label=Text(a.name,13,Brushes.White,true);label.MaxWidth=140;
            preview.Children.Add(new Border{Background=B("#2B3953"),CornerRadius=new CornerRadius(6),Padding=new Thickness(12,8,12,8),Margin=new Thickness(0,3,6,3),Child=H(dot,label),ToolTip=a.name});
        }
        if(active.Length==0) preview.Children.Add(Text(T("请开启至少一个标签","Enable a tab to start"),13,Brushes.White));
        var cap=Text(T("启动预览","TAB PREVIEW")+"    ·    "+active.Length,11,B("#B9C9E5"),true);cap.Margin=new Thickness(0,0,0,4);
        var stack=new StackPanel();stack.Children.Add(cap);
        stack.Children.Add(new ScrollViewer{Content=preview,MaxHeight=85,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        var panel=Box(Pair(stack,Btn("▷  "+T("测试启动","Test launch"),TestLaunch,true)),16);
        panel.Background=B("#15223B");panel.BorderThickness=new Thickness(0);
        DockIt(root,panel,Dock.Top,16);
        var header=Pair(H(Text(T("启动标签","Launch tabs"),17,ink,true),Text("    "+T("拖动排序","Drag to reorder"),12,muted)),
            H(Text("WSL 2",12,muted,true),distro,Glyph("\uE72C",T("重新检测","Rescan"),Scan),Btn("＋ "+T("添加标签","Add tab"),()=>Edit(null))));
        DockIt(root,header,Dock.Top,9);
        var actions=H(Btn(T("导入 JSON","Import JSON"),Import),Btn(T("导出 JSON","Export JSON"),Export),Btn(T("恢复默认","Reset"),Reset));
        DockIt(root,Pair(Text(T("配置仅保存在本机","Settings stay on this device"),12,muted),actions),Dock.Bottom,13);
        bool blocked=Blocked();
        var menu=Box(Pair(H(Switch(cfg.menu,()=>{cfg.menu=!cfg.menu;Save(true);},T("右键菜单","Explorer menu")),
            Text("  "+T("右键菜单","Explorer menu"),14,ink,true),
            Text("    "+(blocked?T("系统已拦截","Blocked"):cfg.menu?T("启动 WSL Agents","Launch WSL Agents"):T("已关闭","Hidden")),12,blocked?amber:muted)),
            H(Btn(T("诊断","Diagnose"),Diagnose),Btn(T("刷新菜单","Refresh menu"),()=>{Notify();status.Text=T("已请求刷新","Refresh sent");}))),10);
        DockIt(root,menu,Dock.Bottom,11);
        rows=new StackPanel();
        scroller=new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var list=Box(scroller,0); list.Padding=new Thickness(1,4,1,4);
        root.Children.Add(list);Content=root;
        foreach(var a in cfg.agents) Row(a);
        scroller.ScrollToVerticalOffset(scroll);
    }
    void Row(Agent a){
        int index=cfg.agents.IndexOf(a);
        var grip=Text("⠿",18,muted);grip.Width=27;grip.Cursor=Cursors.SizeAll;
        var tag=new Border{Width=33,Height=33,CornerRadius=new CornerRadius(9),Background=B(a.color),Child=Text(a.id=="wsl"?">_":a.name.Substring(0,1).ToUpper(),16,Brushes.White,true),Margin=new Thickness(0,0,12,0)};
        ((TextBlock)tag.Child).TextAlignment=TextAlignment.Center;
        var name=Text(a.name,14,ink,true);
        var description=Text(a.Run,11.5,muted);description.ToolTip=a.Run;
        var names=new StackPanel{VerticalAlignment=VerticalAlignment.Center};names.Children.Add(name);names.Children.Add(description);
        bool custom=a.id=="custom", detected=installed!=null && installed.Contains(a.id);
        var found=Text(custom?T("自定义","Custom"):installed==null?(scanError==null?T("检测中","Scanning"):T("检测失败","Scan failed")):detected?T("●  已安装","●  Installed"):T("未检测到","Not found"),12,detected&&!custom?green:muted);
        found.Width=90; found.ToolTip=scanError;
        var permission=Text(a.permission=="full"?T("完全访问","Full access"):custom?T("自定义","Custom"):T("默认权限","Default"),12,a.permission=="full"?amber:muted,true);permission.Width=89;
        var up=Glyph("\uE74A",T("上移","Up"),()=>Move(a,index-1));up.IsEnabled=index>0;
        var down=Glyph("\uE74B",T("下移","Down"),()=>Move(a,index+1));down.IsEnabled=index<cfg.agents.Count-1;
        var controls=H(found,permission,up,down,Glyph("\uE70F",T("编辑","Edit")+" "+a.name,()=>Edit(a)),
          Switch(a.enabled,()=>{a.enabled=!a.enabled; Save();},a.name));
        var row=Pair(names,controls); var handle=H(grip,tag);
        DockPanel.SetDock(handle,Dock.Left);row.Children.Insert(0,handle);
        var border=new Border{Background=card,Child=row,Padding=new Thickness(15,5,14,5),MinHeight=52,BorderBrush=line,BorderThickness=new Thickness(0,index==0?0:1,0,0),AllowDrop=true};
        border.MouseEnter+=(s,e)=>border.Background=tint;
        border.MouseLeave+=(s,e)=>border.Background=card;
        Point start=new Point();
        handle.MouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(handle);handle.CaptureMouse();};
        handle.MouseLeftButtonUp+=(s,e)=>handle.ReleaseMouseCapture();
        handle.MouseMove+=(s,e)=>{
            if(handle.IsMouseCaptured && e.LeftButton==MouseButtonState.Pressed && (start-e.GetPosition(handle)).Length>5){
                handle.ReleaseMouseCapture();drag=a;
                try{DragDrop.DoDragDrop(handle,"reorder",DragDropEffects.Move);}finally{drag=null;}
            }
        };
        border.DragOver+=(s,e)=>{
            e.Effects=drag==null?DragDropEffects.None:DragDropEffects.Move;
            if(drag!=null){
                border.Background=tint; double y=e.GetPosition(scroller).Y;
                if(y<25)scroller.LineUp(); if(y>scroller.ActualHeight-25)scroller.LineDown();
            }
            e.Handled=true;
        };
        border.DragLeave+=(s,e)=>border.Background=card;
        border.Drop+=(s,e)=>{if(drag!=null)Move(drag,index);};
        rows.Children.Add(border);
    }
    Agent drag;
    void Move(Agent a,int index){cfg.agents.Remove(a);cfg.agents.Insert(index,a);Save();}
    void Save(bool notify=false){
        try {cfg.Write(Config.FileName); saved=Clone(cfg);}
        catch(Exception e){cfg=Clone(saved);MessageBox.Show(this,e.Message,TitleText); }
        Draw(); if(notify)Notify();
    }
    async void Scan(){
        int run=++generation;
        string d=cfg.distribution;
        scanError=null; installed=null; Draw();
        try { var result=await Task.Run(()=>Terminal.Detect(d)); if(run==generation)installed=result; }
        catch(Exception e){if(run==generation)scanError=e.Message;}
        if(run==generation) Draw();
    }
    bool Confirm(string text)=>MessageBox.Show(this,text,TitleText,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
    Window Dialog(string title,double width,double height){
        return new Window{Title=title,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=width,Height=Math.Min(height,SystemParameters.WorkArea.Height-16),Background=Background,Foreground=ink,FontFamily=FontFamily,FontSize=13,MinHeight=350,MinWidth=420,Icon=Icon};
    }
    TextBox Input(string value,int max){
        return new TextBox{Text=value,MaxLength=max,Background=card,Foreground=ink,BorderBrush=line,Padding=new Thickness(9,7,9,7),VerticalContentAlignment=VerticalAlignment.Center};
    }
    void Edit(Agent old){
        var draft=old?.Copy()??Config.Preset(8);
        if(old==null){draft.name="";draft.enabled=true;}
        var dlg=Dialog(old==null?T("添加标签","Add tab"):T("编辑标签","Edit tab"),505,540);
        var body=new StackPanel();
        var root=new DockPanel{Margin=new Thickness(22)};
        Action<string,FrameworkElement> field=(label,element)=>{
            var title=Text(label,12,muted,true); title.Margin=new Thickness(0,8,0,5);
            body.Children.Add(title);body.Children.Add(element);
        };
        var name=Input(draft.name,32);
        var cmd=Input(draft.Run,1024);
        var full=new CheckBox{Content=T("完全访问 · 跳过工具审批","Full access · skip tool approvals"),Foreground=ink,IsChecked=draft.permission=="full",Margin=new Thickness(0,14,0,0)};
        var palette=H();
        Action update=()=>{
            cmd.IsReadOnly=draft.id!="custom";
            cmd.Text=draft.Run;
            full.Visibility=draft.FullAllowed?Visibility.Visible:Visibility.Collapsed;
            full.IsChecked=draft.permission=="full";
            palette.Children.Clear();
            foreach(var color in Config.Colors){
                var swatch=Btn(color==draft.color?"✓":"",null,false,color);
                swatch.Width=36;swatch.Padding=new Thickness(0);swatch.Background=B(color);swatch.Foreground=Brushes.White;
                swatch.Click+=(s,e)=>{draft.color=color;foreach(Button btn in palette.Children)btn.Content=btn==swatch?"✓":"";};
                palette.Children.Add(swatch);
            }
        };
        var types=Config.Names.ToArray(); types[8]=T("自定义命令","Custom command");
        field(T("类型","Type"),Combo(types,Array.IndexOf(Config.Ids,draft.id),i=>{
            var next=Config.Preset(i);
            next.enabled=draft.enabled; draft=next; name.Text=i==8?"":draft.name;update();
        }));
        field(T("标签名称","Tab title"),name);
        field(T("启动命令","Command"),cmd);
        body.Children.Add(full);
        full.Click+=(s,e)=>{draft.permission=full.IsChecked==true?"full":"default";cmd.Text=draft.Run;};
        var hint=Text(T("仅在可信目录使用高权限。自定义命令会交给 Bash 执行，请用环境变量引用密钥。","Use full access only in trusted folders. Custom commands run in Bash. Reference secrets via environment variables."),12,muted);
        hint.TextWrapping=TextWrapping.Wrap;hint.Margin=new Thickness(0,10,0,3);body.Children.Add(hint);
        field(T("标签颜色","Tab color"),palette);update();
        var buttons=H(Btn(T("取消","Cancel"),()=>dlg.Close()),Btn(T("保存","Save"),()=>{
            draft.name=name.Text.Trim();
            if(draft.id=="custom")draft.command=cmd.Text.Trim();
            try {draft.Validate();}catch(Exception ex){MessageBox.Show(dlg,ex.Message);return;}
            if(draft.permission=="full" && (old?.permission!="full"||old.id!=draft.id) &&
               MessageBox.Show(dlg,T("这个工具可以跳过操作审批，可能修改项目外的文件。确认开启？","This tool may modify files outside your workspace without approval. Enable?"),TitleText,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            if(old==null)cfg.agents.Add(draft);else cfg.agents[cfg.agents.IndexOf(old)]=draft;
            dlg.Close();Save();if(old==null)scroller.ScrollToEnd();
        },true));
        if(old!=null){
            var del=Btn(T("删除","Remove"),()=>{
                if(cfg.agents.Count==1){MessageBox.Show(dlg,T("至少保留一个标签","Keep at least one tab"));return;}
                if(MessageBox.Show(dlg,T("删除标签？","Remove tab?")+" "+old.name,TitleText,MessageBoxButton.YesNo)==MessageBoxResult.Yes){cfg.agents.Remove(old);dlg.Close();Save();}
            });
            DockIt(root,Pair(H(del),buttons),Dock.Bottom,12);
        }else {buttons.HorizontalAlignment=HorizontalAlignment.Right;DockIt(root,buttons,Dock.Bottom,12);}
        root.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        dlg.Content=root;dlg.ShowDialog();
    }
    void TestLaunch(){
        using(var picker=new System.Windows.Forms.FolderBrowserDialog{Description=T("选择可信目录启动已启用的标签","Pick a trusted folder for these tabs"),ShowNewFolderButton=false}){
            if(picker.ShowDialog(new OwnerHandle(this))!=System.Windows.Forms.DialogResult.OK)return;
            if(cfg.agents.Any(a=>a.enabled&&(a.permission=="full"||a.id=="custom")) &&
                !Confirm(T("将在此目录运行高权限或自定义命令，继续吗？","Run full-access or custom commands here?")+"\n"+picker.SelectedPath))return;
            Terminal.Launch(cfg,picker.SelectedPath);
        }
    }
    class OwnerHandle:System.Windows.Forms.IWin32Window{
        public IntPtr Handle {get;}
        public OwnerHandle(Window w){Handle=new System.Windows.Interop.WindowInteropHelper(w).Handle;}
    }
    void Reset(){
        if(!Confirm(T("恢复默认标签与权限？现有自定义标签将被移除。","Reset tabs and permissions? This removes custom tabs.")))return;
        var previous=cfg.distribution; cfg=Config.Defaults();cfg.distribution=previous;Save(true);Scan();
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
        Config candidate=Config.Read(picker.FileName);
        var distros=Terminal.Distros();
        string note="";
        if(!distros.Contains(candidate.distribution)){
            if(distros.Length==0)throw new InvalidOperationException(T("未找到 WSL 2 发行版","No WSL 2 distribution found"));
            note=candidate.distribution+" → ";
            candidate.distribution=distros.Contains(cfg.distribution)?cfg.distribution:distros[0];
        }
        IsEnabled=false;
        HashSet<string> available;
        try {available=await Task.Run(()=>Terminal.Detect(candidate.distribution));}finally{IsEnabled=true;Activate();}
        var preview=new StringBuilder(note+candidate.distribution+"\n\n");
        foreach(var a in candidate.agents) {
            bool missing=a.id!="custom" && !available.Contains(a.id);
            if(missing)a.enabled=false;
            preview.AppendLine((a.enabled?"●  ":"○  ")+a.name+(missing?T("  · 未安装，已关闭","  · missing, disabled"):"")+(a.permission=="full"?T("  · 完全访问","  · full access"):""));
            preview.AppendLine("    "+a.Run+"\n");
        }
        var dlg=Dialog(T("预览导入","Review import"),600,610);
        var root=new DockPanel{Margin=new Thickness(22)};
        var head=Text(T("确认后替换当前配置。导入不会执行命令。","Import replaces settings. No commands run on import."),14,ink,true);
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
        if(dlg.ShowDialog()==true){cfg=candidate; Save(true);Scan();}
    }
    void Diagnose(){
        var report=new StringBuilder();
        report.AppendLine("WSL 2    "+string.Join(", ",Terminal.Distros()));
        report.AppendLine("Windows Terminal    "+(File.Exists(Terminal.Wt)?"✓":T("未检测到","Not detected")));
        report.AppendLine(T("菜单开关","Menu")+"    "+(cfg.menu?"ON":"OFF"));
        report.AppendLine(Blocked()?T("系统已拦截此扩展，请联系设备管理员。","Blocked by system. Contact your administrator."):T("未发现匹配的拦截记录","No matching block entry"));
        try {var o=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(clsid)));Marshal.ReleaseComObject(o);report.AppendLine("Explorer COM    ✓");}
        catch {report.AppendLine(T("扩展未注册或无法加载","Extension unavailable"));}
        if(scanError!=null) report.AppendLine(scanError);
        report.AppendLine("\n"+Config.FileName);
        MessageBox.Show(this,report.ToString(),TitleText);
    }
}
}
