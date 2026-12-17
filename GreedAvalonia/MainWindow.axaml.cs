using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FluentAvalonia.UI.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Greed.Localization;
using Greed.Models;
using Greed.Platform;
using Greed.Rtf;

namespace Greed;

/// <summary>Port of Greed/MainWindow.xaml.cs. Behaviour is kept; only the platform bits changed.</summary>
public partial class MainWindow : Window
{
    readonly PresetStore _presets = PresetStore.Default;

    public MainWindow()
    {
        InitializeComponent();
        LangSwitch(CultureInfo.CurrentCulture.Name);
        DataContext = new MainClass.MainConfig();
        Opened += OnOpened;
        Closing += WindowClosing;
        // see RefreshSelectedSection; also on opening a tab, whose power switch may have been flipped from its header
        AddHandler(ToggleButton.IsCheckedChangedEvent, (_, _) => ScheduleSectionRefresh());
        Sections.SelectionChanged += (_, e) =>
        {
            if (e.Source == Sections) // not the combo boxes inside the sections
                ScheduleSectionRefresh();
        };
        AddHandler(LostFocusEvent, (_, e) =>
        {
            if (e.Source is Visual v && v.FindAncestorOfType<FANumberBox>(includeSelf: true) != null)
                ScheduleSectionRefresh();
        });
    }

    bool _refreshQueued, _refreshing;

    void ScheduleSectionRefresh()
    {
        if (_refreshing || _refreshQueued)
            return;
        _refreshQueued = true;
        Dispatcher.UIThread.Post(RefreshSelectedSection, DispatcherPriority.Input);
    }

    /// <summary>
    /// The models have no INotifyPropertyChanged. WPF coped: after a binding wrote a property it updated
    /// every other binding on that property (PropertyDescriptor change tracking), which is what makes a
    /// section's power switch enable its controls. Avalonia only listens to INotifyPropertyChanged, so
    /// after the user changes a value the open section's bindings are re-read from the model instead.
    /// The tab headers bind the same Enable* values, which they wrote themselves, so they're up to date.
    /// </summary>
    void RefreshSelectedSection()
    {
        _refreshQueued = false;
        if (Sections.SelectedItem is not TabItem { Content: ScrollViewer { Content: Control view } })
            return;
        _refreshing = true;
        try
        {
            view.DataContext = null;
            view.ClearValue(DataContextProperty); // inherit again, so a later preset load still reaches it
        }
        finally
        {
            _refreshing = false;
        }
    }

    MainClass.MainConfig Config => (MainClass.MainConfig)DataContext;

    string PresetName
    {
        get => Presets.Text ?? "";
        set => Presets.Text = value;
    }

    async void OnOpened(object sender, EventArgs e)
    {
        if (!File.Exists(Path.Combine(GreedPaths.ModFolder, "ServerValueModifier.dll")))
        {
            if (!await Popup.ShowResourceAsync(this, "SVMWrongInstallation", "\n\n" + GreedPaths.GameRoot))
            {
                Close();
                return;
            }
        }
        else
        {
            await ToList();
        }
        await LoadLastPreset();
#if DEBUG
        await RunSelfTestIfRequested();
#endif
    }

    void LangSwitchClick(object sender, RoutedEventArgs e) => LangSwitch(((MenuItem)sender).Tag?.ToString());

    void LangSwitch(string culture)
    {
        var texts = Localizer.Apply(culture ?? "en-US");
        RtfView.Show(WelcomeMessage, texts.Hello);
        RtfView.Show(Faq, texts.Faq);
    }

    async Task ToList()
    {
        if (!Directory.Exists(GreedPaths.PresetsFolder))
        {
            if (!await Popup.ShowResourceAsync(this, "MissingPresetFolder"))
                return;
            Directory.CreateDirectory(GreedPaths.PresetsFolder);
        }
        string current = PresetName;
        Presets.ItemsSource = _presets.List();
        PresetName = current;
    }

    async void SavePreset(object sender, RoutedEventArgs e)
    {
        try
        {
            if (PresetName is "null" or "Null")
            {
                await Popup.ShowResourceAsync(this, "PresetNamedNullError");
                return;
            }
            if (!await CheckName())
                return;
            string name = string.IsNullOrEmpty(PresetName) ? "Noname" : PresetName;
            await _presets.SaveAsync(name, Config);
            await ToList();
            PresetName = name;
            _ = Flash(Save, "Saved", "SaveButton");
        }
        catch (Exception ex)
        {
            await Popup.ShowResourceAsync(this, "ApplyFailedUnknown", ex.Message);
        }
    }

    async Task<bool> CheckName()
    {
        if (_presets.Exists(PresetName))
            return await Popup.ShowResourceAsync(this, "OverridePreset");
        if (!PresetNameRegex().IsMatch(PresetName))
            return true;
        await Popup.ShowResourceAsync(this, "PresetNameFail");
        return false;
    }

    async void LoadPreset(object sender, RoutedEventArgs e)
    {
        if (PresetName == "")
        {
            if (!_presets.Exists("Noname"))
            {
                await Popup.ShowResourceAsync(this, "NothingToLoad");
                return;
            }
            PresetName = "Noname";
            await Popup.ShowResourceAsync(this, "NonameLoaded");
        }
        if (await LoadFunc())
            _ = Flash(Load, "Loaded", "LoadButton");
    }

    async Task<bool> LoadFunc()
    {
        try
        {
            // WPF Greed had to load twice to work around its NumberBox converters; bindings here don't need it.
            DataContext = await _presets.LoadAsync(PresetName);
            return true;
        }
        catch (FileNotFoundException)
        {
            await Popup.ShowResourceAsync(this, "FileNotFoundException");
        }
        catch (JsonException ex)
        {
            await Popup.ShowResourceAsync(this, "CorruptedJSON", "\n" + ex.Message);
        }
        catch (UnauthorizedAccessException)
        {
            await Popup.ShowResourceAsync(this, "NoAccess");
        }
        catch (Exception ex)
        {
            await Popup.ShowResourceAsync(this, "ApplyFailedUnknown", ex.Message);
        }
        return false;
    }

    async void Apply_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!Directory.Exists(GreedPaths.LoaderFolder))
            {
                if (!await Popup.ShowResourceAsync(this, "MissingLoaderFolder"))
                    return;
                Directory.CreateDirectory(GreedPaths.LoaderFolder);
            }
            if (PresetName == "")
            {
                if (_presets.Exists("Noname"))
                {
                    await _presets.ApplyAsync("Noname");
                    await Popup.ShowResourceAsync(this, "NonameApplied");
                }
                else
                {
                    await Popup.ShowResourceAsync(this, "NothingToApply");
                }
            }
            else
            {
                await _presets.ApplyAsync(PresetName);
                _ = Flash(Apply, "Applied", "ApplyButton");
            }
        }
        catch (Exception ex)
        {
            await Popup.ShowResourceAsync(this, "ApplyFailedUnknown", ex.Message);
        }
    }

    /// <summary>Shows "Saved"/"Loaded"/"Applied" on the button for a moment.</summary>
    static async Task Flash(TextBlock label, string doneKey, string normalKey)
    {
        label.Text = App.Text(doneKey);
        await Task.Delay(1500);
        label.Bind(TextBlock.TextProperty, label.GetResourceObservable(normalKey));
    }

    async void RunEverything(object sender, RoutedEventArgs e)
    {
        bool linux = OperatingSystem.IsLinux();
        string server = Path.Combine(GreedPaths.Runtime, SptProcesses.ServerExecutable(linux));
        string launcher = Path.Combine(GreedPaths.Runtime, SptProcesses.LauncherExecutable(linux));
        try
        {
            if (!SptProcesses.IsRunning(server) && await SptProcesses.StartAsync(server, isConsole: true))
                await Popup.ShowAsync(this, "No terminal emulator found: the SPT server runs in the background without a window. Set $TERMINAL to your terminal to see its log.");
            if (!SptProcesses.IsRunning(launcher))
                await SptProcesses.StartAsync(launcher, isConsole: false);
        }
        catch (Exception ex)
        {
            await Popup.ShowResourceAsync(this, "RunFailed", "\n\n" + ex.Message);
        }
    }

    void CloseEverything(object sender, RoutedEventArgs e)
    {
        bool linux = OperatingSystem.IsLinux();
        SptProcesses.Close(Path.Combine(GreedPaths.Runtime, SptProcesses.ServerExecutable(linux)));
        SptProcesses.Close(Path.Combine(GreedPaths.Runtime, SptProcesses.LauncherExecutable(linux)));
    }

    async void PresetFolder(object sender, RoutedEventArgs e)
    {
        if (Directory.Exists(GreedPaths.PresetsFolder))
            await Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(GreedPaths.PresetsFolder));
        else
            await Popup.ShowResourceAsync(this, "PresetFolderDeleted");
    }

    async Task RunURL(string resource, string url)
    {
        if (await Popup.ShowResourceAsync(this, resource))
            await Launcher.LaunchUriAsync(new Uri(url));
    }

    async void ItemFinder(object sender, RoutedEventArgs e) => await RunURL("IDFinder", "https://tarkynator.com/");
    async void SPTDiscord(object sender, RoutedEventArgs e) => await RunURL("SPTLink", "https://discord.gg/Xn9msqQZan");
    async void SPTWEB(object sender, RoutedEventArgs e) => await RunURL("SPTWeb", "https://sp-mod.com");
    async void ModLink(object sender, RoutedEventArgs e) => await RunURL("ModPage", "https://sp-mod.com/mod/236/server-value-modifier-svm");
    async void GitHubLink(object sender, RoutedEventArgs e) => await RunURL("GitHubLink", "https://github.com/GhostFenixx?tab=repositories");
    async void FikaDiscord(object sender, RoutedEventArgs e) => await RunURL("FikaLink", "https://discord.gg/HknsaAjGvX");
    async void WikiPage(object sender, RoutedEventArgs e) => await RunURL("WikiPage_Link", "https://escapefromtarkov.fandom.com/wiki/Escape_from_Tarkov_Wiki");

    async void Disclaimer(object sender, RoutedEventArgs e) => await Popup.ShowResourceAsync(this, "DisclaimerText");
    async void ThanksTo(object sender, RoutedEventArgs e) => await Popup.ShowResourceAsync(this, "ThanksToText");
    async void License(object sender, RoutedEventArgs e) => await Popup.ShowResourceAsync(this, "LicenseText");
    async void ChangelogOpen(object sender, RoutedEventArgs e) => await Popup.ShowResourceAsync(this, "ChangelogText");

    void WindowClosing(object sender, WindowClosingEventArgs e)
    {
        if (LoadLast.IsChecked)
            SaveGreedConfig(true);
    }

    void LoadLast_Click(object sender, RoutedEventArgs e) => SaveGreedConfig(LoadLast.IsChecked);

    void SaveGreedConfig(bool loadLast)
    {
        try
        {
            File.WriteAllText(GreedPaths.ConfigFile, (loadLast ? "true," : "false,") + PresetName, Encoding.UTF8);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine("Greed: couldn't save GreedConfig: " + ex.Message);
        }
    }

    async Task LoadLastPreset()
    {
        if (!File.Exists(GreedPaths.ConfigFile))
            return;
        string[] load = (await File.ReadAllTextAsync(GreedPaths.ConfigFile, Encoding.UTF8)).Split(',', 2);
        if (load[0] == "true" && load.Length > 1)
        {
            LoadLast.IsChecked = true;
            PresetName = load[1];
            await LoadFunc();
        }
    }

    void Dragger(object sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    void ResizeGrip(object sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginResizeDrag(WindowEdge.SouthEast, e);
    }

    void AppMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    void AppMaximize(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    void AppClose(object sender, RoutedEventArgs e) => Close();

    [GeneratedRegex("(?:\\W)")]
    private static partial Regex PresetNameRegex();
}
