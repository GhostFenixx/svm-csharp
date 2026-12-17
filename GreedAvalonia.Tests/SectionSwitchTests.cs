using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FluentAvalonia.UI.Controls;
using Greed;

namespace GreedAvalonia.Tests;

// The models have no INotifyPropertyChanged. WPF still updated every binding on a property that a
// binding had just written (PropertyDescriptor); the Avalonia port must do the same.
public class SectionSwitchTests
{
    static (MainWindow window, TabItem tab) OpenTab(string viewName)
    {
        var window = new MainWindow();
        window.Show();
        var tabs = window.FindControl<TabControl>("Sections")!;
        var tab = tabs.Items.OfType<TabItem>().First(t => (t.Content as ScrollViewer)?.Content?.GetType().Name == viewName);
        tabs.SelectedItem = tab;
        Dispatcher.UIThread.RunJobs();
        return (window, tab);
    }

    static CheckBox HeaderSwitch(TabItem tab) =>
        ((Control)tab.Header!).GetLogicalDescendants().OfType<CheckBox>().Single(c => c.Classes.Contains("SectionSwitch"));

    static Grid SectionGrid(TabItem tab) =>
        ((Control)((ScrollViewer)tab.Content!).Content!).GetLogicalDescendants().OfType<Grid>().First(g => g.Classes.Contains("Enablers"));

    [AvaloniaFact]
    public void TabHeaderSwitch_EnablesTheSection()
    {
        var (window, tab) = OpenTab("Items");
        var grid = SectionGrid(tab);
        Assert.False(grid.IsEnabled);

        HeaderSwitch(tab).IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.True(grid.IsEnabled);
        window.Close();
    }

    [AvaloniaFact]
    public void TabHeaderSwitch_DisablesItAgain()
    {
        var (window, tab) = OpenTab("PMC");
        var toggle = HeaderSwitch(tab);
        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        toggle.IsChecked = false;
        Dispatcher.UIThread.RunJobs();

        Assert.False(SectionGrid(tab).IsEnabled);
        window.Close();
    }

    [AvaloniaFact]
    public void SubSectionSwitch_EnablesItsPanel()
    {
        var (window, tab) = OpenTab("PMC");
        HeaderSwitch(tab).IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        // "Chances" expander: header switch bound to PMC.ChancesEnable, panel IsEnabled bound to it too
        var view = (Control)((ScrollViewer)tab.Content!).Content!;
        var sub = view.GetLogicalDescendants().OfType<CheckBox>().First(c => c.Classes.Contains("SectionSwitch"));
        var panel = sub.FindLogicalAncestorOfType<Expander>()!.Content as StackPanel;
        Assert.False(panel!.IsEnabled);

        sub.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.True(panel.IsEnabled);
        window.Close();
    }

    [AvaloniaFact]
    public void LoadingAPresetAfterASwitch_StillShowsThePreset()
    {
        var (window, tab) = OpenTab("Items");
        HeaderSwitch(tab).IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var fresh = new Greed.Models.MainClass.MainConfig();   // everything off
        window.DataContext = fresh;
        Dispatcher.UIThread.RunJobs();

        Assert.False(SectionGrid(tab).IsEnabled);
        Assert.False(HeaderSwitch(tab).IsChecked);
        window.Close();
    }

    [AvaloniaFact]
    public void SwitchOnAnotherTabsHeader_SectionIsEnabledWhenOpened()
    {
        var (window, items) = OpenTab("Items");
        var tabs = window.FindControl<TabControl>("Sections")!;
        var pmc = tabs.Items.OfType<TabItem>().First(t => (t.Content as ScrollViewer)?.Content?.GetType().Name == "PMC");

        HeaderSwitch(pmc).IsChecked = true;   // Items stays the open tab
        Dispatcher.UIThread.RunJobs();
        tabs.SelectedItem = pmc;
        Dispatcher.UIThread.RunJobs();

        Assert.True(SectionGrid(pmc).IsEnabled);
        window.Close();
    }
}
