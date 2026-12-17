using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Greed.UserControls;

public partial class Items : UserControl
{
    public Items()
    {
        InitializeComponent();
    }

    // The currency and ammo expanders open and close together.
    void CurrencyAmmoExpander_Collapsed(object sender, RoutedEventArgs e)
    {
        if (AmmoExpander is not null && CurrencyExpander is not null)
        {
            AmmoExpander.IsExpanded = false;
            CurrencyExpander.IsExpanded = false;
        }
    }

    void CurrencyAmmoExpander_Expanded(object sender, RoutedEventArgs e)
    {
        if (AmmoExpander is not null && CurrencyExpander is not null)
        {
            AmmoExpander.IsExpanded = true;
            CurrencyExpander.IsExpanded = true;
        }
    }
}
