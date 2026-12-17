#if DEBUG
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace Greed;

/// <summary>
/// Debug builds only: GREED_SELFTEST_SHOTS=&lt;dir&gt; opens every tab with all sections switched on,
/// saves a PNG of each and exits. Lets the UI be checked without clicking through it.
/// </summary>
public partial class MainWindow
{
    async Task RunSelfTestIfRequested()
    {
        string dir = Environment.GetEnvironmentVariable("GREED_SELFTEST_SHOTS");
        if (string.IsNullOrEmpty(dir))
            return;
        Directory.CreateDirectory(dir);
        if (Environment.GetEnvironmentVariable("GREED_SELFTEST_LANG") is { Length: > 0 } lang)
            LangSwitch(lang);
        var config = Config ?? new Models.MainClass.MainConfig();
        SwitchEverythingOn(config);
        DataContext = null; // the models don't raise PropertyChanged: rebind to show the new values
        DataContext = config;
        for (int i = 0; i < Sections.ItemCount; i++)
        {
            Sections.SelectedIndex = i;
            await Task.Delay(400);
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Render);
            var size = new PixelSize((int)Bounds.Width, (int)Bounds.Height);
            using var bitmap = new RenderTargetBitmap(size);
            bitmap.Render(this);
            bitmap.Save(Path.Combine(dir, $"tab{i:00}.png"));
        }
        Close();
    }

    static void SwitchEverythingOn(object node, int depth = 0)
    {
        if (node == null || depth > 4)
            return;
        foreach (var p in node.GetType().GetProperties())
        {
            if (p.PropertyType == typeof(bool) && p.CanWrite && p.Name.StartsWith("Enable"))
                p.SetValue(node, true);
            else if (p.PropertyType.IsClass && p.PropertyType != typeof(string) && p.GetIndexParameters().Length == 0)
                SwitchEverythingOn(p.GetValue(node), depth + 1);
        }
    }
}
#endif
