using System.Reflection;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Greed.UserControls;

public partial class CSM : UserControl
{
    public CSM()
    {
        InitializeComponent();
    }

    // Installs the HideSpecialIconGrids client plugin into BepInEx/plugins (embedded when it was built).
    async void InstallPlugin(object sender, RoutedEventArgs e)
    {
        var owner = TopLevel.GetTopLevel(this) as Window;
        string pluginsFolder = Path.Combine(GreedPaths.GameRoot, "BepInEx", "plugins");
        const string pluginName = "HideSpecialIconGrids.dll";
        try
        {
            string target = Path.Combine(pluginsFolder, pluginName);
            if (File.Exists(target))
            {
                await Popup.ShowResourceAsync(owner, "InstallationAlreadyDone");
                return;
            }
            using Stream plugin = Assembly.GetExecutingAssembly().GetManifestResourceStream("Greed.Resources.HideSpecialIconGrids.dll")
                ?? throw new FileNotFoundException("This Greed build doesn't include " + pluginName + ".");
            using (var file = File.Create(target))
                await plugin.CopyToAsync(file);
            await Popup.ShowResourceAsync(owner, "InstallPluginComplete");
        }
        catch (Exception ex)
        {
            await Popup.ShowResourceAsync(owner, "InstallPluginFailed", "\n\n" + ex.Message);
        }
    }
}
