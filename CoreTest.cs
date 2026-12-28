using System;
using System.IO;
using System.Linq;
using Launcher;
class CoreTest {
    static void Check(bool ok){if(!ok)throw new Exception("Assertion failed");}
    static void Reject(Action test){try{test();}catch(InvalidDataException){return;}throw new Exception("invalid import accepted");}
    static void Main(string[] args){
        var c=Config.Defaults(true);
        Console.WriteLine(string.Join(",",Terminal.Distros()));
        Console.WriteLine(string.Join(",",Terminal.Detect(c.distribution)));
        var file=Path.GetTempFileName();
        try {
            c.Write(file);
            c=Config.Read(file);
            Check(c.agents[0].Run.Contains("never") && c.agents[1].Run.Contains("skip-permissions"));
            Check(c.agents.Count==8 && c.agents.Count(a=>a.enabled)==3);
            c.agents.Reverse();
            c.Write(file); Check(Config.Read(file).agents[0].id=="wsl");
            c.language="en"; c.menu=false; c.Write(file);
            var restored=Config.Read(file);
            Check(!restored.menu && restored.language=="en");
            string header=File.ReadAllText(file).Replace(" ","").Replace("\r","").Replace("\n","");
            Check(header.StartsWith("{\"language\":\"en\",\"menu\":false"));
            c.agents[0].command="echo unexpected"; Reject(c.Validate); c.agents[0].command=null;
            c.agents[0].permission="full"; Reject(c.Validate); c.agents[0].permission="default";
            c.agents[0].name="终端 1"; c.Write(file);
            Check(Config.Read(file).agents[0].name=="终端 1");
            c.version=99; Reject(c.Validate); c.version=1;
            c.distribution="Ubuntu; whoami"; Reject(c.Validate); c.distribution="Ubuntu";
            c.agents[0].name="bad; cmd"; Reject(c.Validate);
            c.agents.Clear();
            foreach(string name in new[]{"Codex","Claude","agy"}) {
                var a=Config.Preset(8); a.enabled=true; a.name=name; a.command="pwd -P > .test-"+name+"; sleep 8"; c.agents.Add(a);
            }
            c.Write(file); c=Config.Read(file);
            var line=Terminal.Arguments(c,@"C:\测试 $(false); &");
            Check(!line.Contains("false") && !line.Contains("pwd -P") && line.Contains("--title \"Claude\""));
            Check(line.EndsWith(" ; focus-tab -t 0"));
            var pair=Config.Defaults();
            pair.agents.RemoveAt(2);
            pair.agents.Reverse();
            var two=Terminal.Arguments(pair,@"C:\");
            Check(two.Split(new[]{"new-tab"},StringSplitOptions.None).Length==3);
            Check(two.IndexOf("Claude Code")<two.IndexOf("Codex"));
            Check(two.EndsWith(" ; focus-tab -t 0"));
            pair.agents.Single(a=>a.id=="claude").enabled=false;
            Check(!Terminal.Arguments(pair,@"C:\").Contains("focus-tab"));
            if(args.Length==1) Terminal.Launch(c,args[0]);
            c.agents[0].command="tool --token abc"; Reject(c.Validate);
            Console.WriteLine("PASS");
        }finally{File.Delete(file);}
    }
}
