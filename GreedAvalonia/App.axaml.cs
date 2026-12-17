using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Greed;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        // WPF Greed shows the help cursor over anything that has a tooltip.
        ToolTip.TipProperty.Changed.AddClassHandler<Control>((control, e) =>
        {
            if (e.NewValue != null && control.Cursor == null)
                control.Cursor = new Cursor(StandardCursorType.Help);
        });
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();
        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>A string from the current language (WPF: Application.Current.FindResource).</summary>
    public static string Text(string key) =>
        Current!.TryGetResource(key, Current.ActualThemeVariant, out object value) && value is string s ? s : key;
}
