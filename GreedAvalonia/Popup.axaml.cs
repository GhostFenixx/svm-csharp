using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Greed;

/// <summary>Message / confirmation dialog. Ok returns true, Cancel or closing returns false.</summary>
public partial class Popup : Window
{
    public Popup() : this("") { }

    public Popup(string text)
    {
        InitializeComponent();
        Message.Text = text;
    }

    /// <summary>Shows a message from a resource key (looked up in the current language).</summary>
    public static Task<bool> ShowAsync(Window owner, string text) => new Popup(text).ShowDialog<bool>(owner);

    public static Task<bool> ShowResourceAsync(Window owner, string key, string suffix = "") =>
        ShowAsync(owner, App.Text(key) + suffix);

    void OnOkay(object sender, RoutedEventArgs e) => Close(true);

    void OnCancel(object sender, RoutedEventArgs e) => Close(false);

    void Dragger(object sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }
}
