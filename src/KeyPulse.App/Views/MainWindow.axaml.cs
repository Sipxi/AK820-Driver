using Avalonia.Controls;

namespace KeyPulse.App.Views;

public sealed partial class MainWindow : Window
{
    private bool closeAllowed;

    public MainWindow() => InitializeComponent();

    /// <summary>Lets the next close really close the window instead of hiding it to the tray.</summary>
    public void AllowClose() => closeAllowed = true;

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        // Closing hides to the tray; music keeps playing. Quit lives in the tray menu.
        if (!closeAllowed)
        {
            e.Cancel = true;
            Hide();
        }

        base.OnClosing(e);
    }
}
