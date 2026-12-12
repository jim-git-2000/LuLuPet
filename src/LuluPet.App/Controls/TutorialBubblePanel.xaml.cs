using System.Windows;

namespace LuluPet.App.Controls;

public partial class TutorialBubblePanel : System.Windows.Controls.UserControl
{
    public TutorialBubblePanel()
    {
        InitializeComponent();
    }

    public event EventHandler? CloseRequested;

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}
