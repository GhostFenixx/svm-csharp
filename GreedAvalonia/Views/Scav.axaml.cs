using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Greed.UserControls;

public partial class Scav : UserControl
{
    public Scav()
    {
        InitializeComponent();
    }

    // Hostile and friendly are mutually exclusive: ticking one clears the other.
    void HostilitySwitchers(object sender, RoutedEventArgs e)
    {
        if (FriendlyScav.IsChecked == true && HostileScav.IsChecked == true)
            FriendlyScav.IsChecked = false;
    }

    void FriendlySwitchers(object sender, RoutedEventArgs e)
    {
        if (FriendlyScav.IsChecked == true && HostileScav.IsChecked == true)
            HostileScav.IsChecked = false;
    }

    void FriendlyBossSwitchers(object sender, RoutedEventArgs e)
    {
        if (FriendlyBoss.IsChecked == true && HostileBoss.IsChecked == true)
            FriendlyBoss.IsChecked = false;
    }

    void HostilityBossSwitchers(object sender, RoutedEventArgs e)
    {
        if (FriendlyBoss.IsChecked == true && HostileBoss.IsChecked == true)
            HostileBoss.IsChecked = false;
    }
}
