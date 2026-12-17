using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Greed.Controls;

/// <summary>
/// Replaces WPF Greed's PreviewTextInput validation handlers: typed text matching the pattern is
/// rejected before the control sees it. Usage: g:InputFilter.Reject="Number".
/// </summary>
public static partial class InputFilter
{
    public static readonly AttachedProperty<string> RejectProperty =
        AvaloniaProperty.RegisterAttached<InputElement, string>("Reject", typeof(InputFilter));

    public static string GetReject(InputElement element) => element.GetValue(RejectProperty);
    public static void SetReject(InputElement element, string value) => element.SetValue(RejectProperty, value);

    // Same patterns as MainWindow.NumberValidationRegex / TextValidationRegex in WPF Greed.
    [GeneratedRegex("[^0-9.,]+")]
    public static partial Regex Number();

    [GeneratedRegex("[`<>^@!?#%*%:&\\]*$]")]
    public static partial Regex PresetName();

    public static Regex PatternFor(string name) => name switch
    {
        "Number" => Number(),
        "PresetName" => PresetName(),
        _ => null,
    };

    static InputFilter()
    {
        RejectProperty.Changed.AddClassHandler<InputElement>((element, e) =>
        {
            element.RemoveHandler(InputElement.TextInputEvent, OnTextInput);
            if (e.NewValue is string)
                element.AddHandler(InputElement.TextInputEvent, OnTextInput, RoutingStrategies.Tunnel);
        });
    }

    static void OnTextInput(object sender, TextInputEventArgs e)
    {
        if (sender is InputElement element && PatternFor(GetReject(element)) is Regex regex && e.Text is string text && regex.IsMatch(text))
            e.Handled = true;
    }
}
