using System.Windows;

namespace CaptureGame;

public partial class ControlsDialog : Window
{
    public ControlsDialog()
    {
        InitializeComponent();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}