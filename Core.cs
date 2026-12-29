using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Globalization;
using Microsoft.Win32;

namespace Launcher {
[DataContract]
internal sealed class Agent {
    [DataMember(IsRequired=true)] public string id;
    [DataMember(IsRequired=true)] public string name;
    [DataMember(IsRequired=true)] public bool enabled;
    [DataMember(IsRequired=true)] public string color;
    [DataMember(IsRequired=true)] public string permission;
    [DataMember(EmitDefaultValue=false)] public string command;
    public Agent Copy() => (Agent)MemberwiseClone();
    public bool FullAllowed => id=="codex" || id=="claude" || id=="agy";
    public string Run {
        get {
            if(id=="custom") return command;
            string cmd = id=="wsl" ? "bash -i" : id=="dsh" ? "dsh --profile tui" : id;
            if(permission=="full") cmd += id=="codex" ? " --sandbox=danger-full-access --ask-for-approval never" : " --dangerously-skip-permissions";
            return cmd;
        }
    }
    // Heuristic only: never treat a passing result as proof a command is safe to share.
    static readonly Regex Secret = new Regex(
        @"(?:api[_-]?key|token|password|passwd|secret|authorization|access[_-]?key)\b(?:\s*[=:]\s*|\s+)(?![\s'""$]|[=:])\S+"+
        @"|(?:api[_-]?key|token|password|passwd|secret|authorization|access[_-]?key)\b(?:\s*[=:]\s*|\s+)['""](?!\$)[^'""]+"+
        @"|\bbearer\s+(?![\s$])\S+|(?:sk-|gh[pousr]_|github_pat_|xox[baprs]-)[\w-]{12,}|://[^/\s:@]+:[^/\s@]+@|-----BEGIN [A-Z ]*PRIVATE KEY-----",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(250));
    public void Validate() {
        if(id==null || !Config.Ids.Contains(id) || name==null ||
           !Regex.IsMatch(name,@"\A[\p{L}\p{N}][\p{L}\p{N} ._+#()-]{0,31}\z") || name!=name.Trim() ||
           !Regex.IsMatch(color??"", @"\A#[0-9a-fA-F]{6}\z") ||
           !(permission=="default" || (FullAllowed && permission=="full")))
            throw new InvalidDataException("Invalid agent / 名称、颜色或权限无效");
        if(id=="custom") {
            if(string.IsNullOrWhiteSpace(command) || command.Length>1024 ||
               command.Any(c=>char.IsControl(c) || CharUnicodeInfo.GetUnicodeCategory(c)==UnicodeCategory.Format))
                throw new InvalidDataException("Invalid command / 请输入单行命令");
            if(Secret.IsMatch(command))
                throw new InvalidDataException("Possible secret. Use an environment variable. / 可能包含密钥，请改用环境变量。");
        } else if(command!=null) throw new InvalidDataException("Unexpected command / 预设不能附带自定义命令");
    }
}

[DataContract]
internal sealed class Config {
    [DataMember(Order=0,IsRequired=true)] public string language="auto";
    [DataMember(Order=1,IsRequired=true)] public bool menu=true;
    [DataMember(Order=2,IsRequired=true)] public int version=1;
    [DataMember(Order=3,IsRequired=true)] public string distribution="Ubuntu";
    [DataMember(Order=4,IsRequired=true)] public List<Agent> agents=new List<Agent>();
    public static readonly string[] Ids={"codex","claude","agy","opencode","qoder","dsh","copilot","wsl","custom"};
    public static readonly string[] Names={"Codex","Claude Code","Antigravity CLI","OpenCode","Qoder","DeepSeek Harness","GitHub Copilot","WSL","Custom"};
    public static readonly string[] Colors={"#387BE8","#DF744E","#8B62DA","#109986","#E18A30","#5061D8","#A256AD","#448098","#667085"};
    public static Agent Preset(int i) => new Agent{id=Ids[i], name=Names[i], color=Colors[i], permission="default",enabled=i<3};
    public static Config Defaults(bool legacy=false) {
        var c=new Config();
        c.agents.AddRange(Enumerable.Range(0,8).Select(Preset));
        if(legacy) {
            c.agents[0].permission=c.agents[1].permission="full";
            c.agents[1].name="Claude"; c.agents[2].name="agy";
        }
        return c;
    }
    public static Config ForThisMachine() {
        var c=Defaults();
        var distros=Terminal.Distros(out var systemDefault);
        c.distribution=Terminal.Preferred(distros,systemDefault);
        return c;
    }
    public static bool IsInvalid(Exception e) => e is InvalidDataException || e is SerializationException ||
        e is System.Xml.XmlException || e is FormatException || e is RegexMatchTimeoutException;
    public bool Chinese => language=="zh" || (language=="auto" && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="zh");
    public static readonly string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WSLAgentLauncher","settings.json");
    public void Validate() {
        if(version!=1 || !new[]{"zh","en","auto"}.Contains(language) ||
           !Regex.IsMatch(distribution??"", @"\A[a-zA-Z0-9][a-zA-Z0-9._ -]{0,100}\z") ||
           agents==null || agents.Count<1 || agents.Count>48 || agents.Any(a=>a==null))
            throw new InvalidDataException("Invalid or unsupported configuration / 配置格式或版本不支持");
        foreach(var a in agents) a.Validate();
    }
    public static Config Read(string path) {
        using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
            if(f.Length>512*1024) throw new InvalidDataException("JSON > 512 KB");
            var c=(Config)new DataContractJsonSerializer(typeof(Config)).ReadObject(f);
            if(c==null) throw new InvalidDataException("Empty JSON");
            c.Validate(); return c;
        }
    }
    public string Recover(string path) {
        string backup=path+"."+Guid.NewGuid().ToString("N")+".bak";
        Write(path,backup);
        return backup;
    }
    public void Write(string path,string backup=null) {
        Validate();
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var w=JsonReaderWriterFactory.CreateJsonWriter(f,Encoding.UTF8,false,path!=FileName,"  ")){
                new DataContractJsonSerializer(typeof(Config)).WriteObject(w,this);
                w.Flush(); f.Flush(true);
            }
            if(backup!=null || File.Exists(path)) File.Replace(tmp,path,backup); else File.Move(tmp,path);
        } finally { if(File.Exists(tmp)) File.Delete(tmp); }
    }
}

internal static class Terminal {
    public static readonly string Wsl=Path.Combine(Environment.SystemDirectory,"wsl.exe");
    public static readonly string Wt=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Microsoft","WindowsApps","wt.exe");
    // Keep selection in sync with Select-LauncherDistribution. Never probe a helper automatically.
    public static string Preferred(string[] names,string systemDefault) {
        var candidates=names.Where(n=>!Regex.IsMatch(n,
            @"^(?:wsl-rescue|docker-desktop|rancher-desktop|podman-machine)(?:$|[-._ ])",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)).ToArray();
        return candidates.FirstOrDefault(n=>n==systemDefault)
            ?? candidates.FirstOrDefault(n=>n=="Ubuntu")
            ?? candidates.OrderBy(n=>n,StringComparer.OrdinalIgnoreCase).FirstOrDefault(n=>Regex.IsMatch(n,
                @"^(?:ubuntu|debian|fedora|opensuse|sles|kali|archlinux|alpine|oraclelinux|almalinux|rockylinux)(?:$|[-._ 0-9])",
                RegexOptions.IgnoreCase|RegexOptions.CultureInvariant));
    }
    public static string[] Distros() => Distros(out _);
    public static string[] Distros(out string systemDefault) {
        systemDefault=null;
        var list=new List<string>();
        using(var root=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Lxss")) {
            string defaultId=root?.GetValue("DefaultDistribution") as string;
            if(root!=null) foreach(var sub in root.GetSubKeyNames())
                using(var k=root.OpenSubKey(sub)) {
                    var n=k?.GetValue("DistributionName") as string;
                    if(n!=null && Convert.ToInt32(k.GetValue("Version",0))==2 && Regex.IsMatch(n,@"\A[a-zA-Z0-9][a-zA-Z0-9._ -]{0,100}\z")) {
                        list.Add(n);
                        if(string.Equals(sub,defaultId,StringComparison.OrdinalIgnoreCase)) systemDefault=n;
                    }
                }
        }
        return list.ToArray();
    }
    static string WslArgs(string distro) => "-d "+(distro.Contains(" ")?"\""+distro+"\"":distro)+" --cd ~ --exec /bin/bash -lc ";
    const string Env="export PATH=~/.local/bin:~/.qoder/entry:$PATH";
    public static HashSet<string> Detect(string distro) {
        if(!Distros().Contains(distro)) throw new InvalidOperationException("WSL 2 · "+distro);
        string script=Env+"; for x in codex claude agy opencode qoder dsh copilot bash; do type -P $x >/dev/null && echo FOUND-$x; done";
        var info=new ProcessStartInfo(Wsl,WslArgs(distro)+"\""+script+"\""){
            UseShellExecute=false,CreateNoWindow=true, RedirectStandardOutput=true, WorkingDirectory=Environment.SystemDirectory
        };
        using(var p=Process.Start(info)) {
            var output=p.StandardOutput.ReadToEndAsync();
            if(!p.WaitForExit(12000) || !output.Wait(2000)) {
                if(!p.HasExited) p.Kill();
                throw new TimeoutException("WSL timeout / 检测超时");
            }
            var found=new HashSet<string>(output.Result.Split('\n').Select(x=>x.Trim()).Where(x=>x.StartsWith("FOUND-")).Select(x=>x.Substring(6)));
            if(!found.Remove("bash")) throw new InvalidOperationException("WSL /bin/bash");
            found.Add("wsl"); return found;
        }
    }
    static string Encode(string text) => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
    public static string Arguments(Config c,string folder) {
        c.Validate();
        string convert="";
        if(Regex.IsMatch(folder,@"\A[A-Za-z]:\\")) convert="p=$(/usr/bin/wslpath -u $p) && ";
        else {
            string prefix=new[]{@"\\wsl.localhost\",@"\\wsl$\"}.Select(p=>p+c.distribution+@"\").FirstOrDefault(p=>folder.StartsWith(p,StringComparison.OrdinalIgnoreCase));
            if(prefix==null) throw new InvalidOperationException("Select a local folder or / 请选择本地文件夹或 "+c.distribution);
            folder=folder.Substring(prefix.Length-1).Replace('\\','/');
        }
        // Only Base64 goes through the Terminal separator parser. Never interpolate a directory into shell code.
        string start="IFS= && set -f && p=$(echo "+Encode(folder)+" | /usr/bin/base64 -d) && "+convert+"[[ -n $p ]] && cd -- $p && ";
        var tabs=new List<string>();
        foreach(var a in c.agents.Where(x=>x.enabled)){
            string script=Env+"\n"+(a.id=="custom"?"":"exec ")+a.Run;
            // Empty IFS prevents word splitting. A second bash restores normal parsing and keeps the TTY.
            string run=start+"exec /bin/bash -c $(echo "+Encode(script)+" | /usr/bin/base64 -d)";
            tabs.Add("new-tab --title \""+a.name+"\" --tabColor "+a.color+" --suppressApplicationTitle -- \""+Wsl+"\" "+WslArgs(c.distribution)+"\""+run+"\"");
        }
        if(tabs.Count==0) throw new InvalidOperationException("Enable at least one tab / 请先开启至少一个标签");
        var args="-w new "+string.Join(" ; ",tabs);
        // Terminal normally leaves the last new tab selected. Respect the configured order.
        if(tabs.Count>1) args+=" ; focus-tab -t 0";
        if(args.Length+Wt.Length>32000) throw new InvalidOperationException("Too many tabs or long commands / 标签或命令过长");
        return args;
    }
    public static void Launch(Config c,string folder) {
        if(!Directory.Exists(folder)) throw new DirectoryNotFoundException(folder);
        if(!Distros().Contains(c.distribution)) throw new InvalidOperationException("Select an installed WSL 2 distribution / 请在设置中选择可用发行版");
        using(var p=Process.Start(new ProcessStartInfo(Wt,Arguments(c,folder)){UseShellExecute=false, WorkingDirectory=Environment.SystemDirectory})) {}
    }
}
}
