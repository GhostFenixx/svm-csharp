using Avalonia.Controls;

namespace Greed.UserControls;

// The numeric text boxes are filtered with g:InputFilter.Reject="Number" (WPF: PreviewTextInput handler).
public partial class Quests : UserControl
{
    public Quests()
    {
        InitializeComponent();
    }
}
