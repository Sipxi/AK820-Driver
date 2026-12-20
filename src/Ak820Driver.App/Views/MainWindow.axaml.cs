using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Ak820Driver.App.Views;

public sealed partial class MainWindow : Window
{
    private bool closeAllowed;

    public MainWindow() => InitializeComponent();

    /// <summary>Lets the next close really close the window instead of hiding it to the tray.</summary>
    public void AllowClose() => closeAllowed = true;

    protected override void OnPropertyChanged(Avalonia.AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty)
        {
            var maximized = WindowState == WindowState.Maximized;
            MaximizeButton.Content = maximized ? "❐" : "▢";
            ToolTip.SetTip(MaximizeButton, maximized ? "Restore" : "Maximize");

            // A maximized borderless window reaches past the screen edges; pad it back in.
            Padding = maximized ? new Avalonia.Thickness(7) : default;
        }
    }

    private void OnMinimizeClicked(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximizeClicked(object? sender, RoutedEventArgs e) => ToggleMaximized();

    private void OnCloseClicked(object? sender, RoutedEventArgs e) => Close();

    private void ToggleMaximized() =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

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
