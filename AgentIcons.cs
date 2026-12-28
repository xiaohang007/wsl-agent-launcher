using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Launcher {
internal static class AgentIcons {
    // Fixed asset names only. Never load paths or URLs from an imported configuration.
    static readonly Dictionary<string,string> names = new Dictionary<string,string> {
        {"codex","codex-color"}, {"claude","claudecode-color"}, {"agy","antigravity-color"},
        {"opencode","opencode"}, {"qoder","qoder-color"}, {"dsh","deepseek-color"},
        {"copilot","githubcopilot"}
    };
    static readonly Dictionary<string,ImageSource> cache = new Dictionary<string,ImageSource>();

    static ImageSource Source(string id, bool dark) {
        if (!names.TryGetValue(id, out string asset)) return null;
        if (dark && (id=="opencode" || id=="qoder" || id=="copilot")) asset+="-dark";
        if (cache.TryGetValue(asset, out ImageSource source)) return source;
        try {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 128;
            image.UriSource = new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Icons",asset+".png"));
            image.EndInit();
            image.Freeze();
            return cache[asset] = image;
        } catch (IOException) { return null; }
          catch (NotSupportedException) { return null; }
          catch (FileFormatException) { return null; }
    }

    public static FrameworkElement Create(Agent a, bool dark, int size) {
        var source=Source(a.id,dark);
        if(source!=null) {
            var icon=new Image{Source=source,Width=size,Height=size,Stretch=Stretch.Uniform};
            RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.HighQuality);
            return icon;
        }
        // Shell and user-defined tabs have no vendor logo.
        var path=new System.Windows.Shapes.Path {
            Data=Geometry.Parse(a.id=="wsl" ? "M4,6 L10,12 4,18 M12,18 L20,18" :
                "M7,6 L2,12 7,18 M17,6 L22,12 17,18 M14,3 L10,21"),
            Stroke=Brushes.White,StrokeThickness=2.3,StrokeStartLineCap=PenLineCap.Round,
            StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round
        };
        var square=new Canvas{Width=24,Height=24};
        square.Children.Add(path);
        return new Border {Width=size,Height=size,CornerRadius=new CornerRadius(size*.24),
            Background=(Brush)new BrushConverter().ConvertFromString(a.color),
            Child=new Viewbox{Child=square,Margin=new Thickness(size*.1)}};
    }
}
}
