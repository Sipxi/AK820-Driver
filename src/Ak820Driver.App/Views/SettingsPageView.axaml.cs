using Ak820Driver.App.Controls;
using Ak820Driver.App.Services.Hotkeys;
using Ak820Driver.App.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Ak820Driver.App.Views;

public sealed partial class SettingsPageView : UserControl
{
    private Window? window;

    public SettingsPageView()
    {
        InitializeComponent();

        // Tunnel, so Space, Enter and arrows reach the recorder before the focused button uses them.
        AddHandler(KeyDownEvent, OnRecordingKeyDown, RoutingStrategies.Tunnel);
    }

    private HotkeyController? Hotkeys => (DataContext as SettingsPageViewModel)?.Hotkeys;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        window = TopLevel.GetTopLevel(this) as Window;
        if (window is not null)
        {
            window.Deactivated += OnWindowDeactivated;
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (window is not null)
        {
            window.Deactivated -= OnWindowDeactivated;
            window = null;
        }

        Hotkeys?.StopRecording();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnGestureClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: HotkeyBinding binding } button)
        {
            Hotkeys?.StartRecording(binding);
            button.Focus();
        }
    }

    private void OnGestureLostFocus(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: HotkeyBinding { IsRecording: true } })
        {
            Hotkeys?.StopRecording();
        }
    }

    private void OnWindowDeactivated(object? sender, EventArgs e) => Hotkeys?.StopRecording();

    private void OnRecordingKeyDown(object? sender, KeyEventArgs e)
    {
        if (Hotkeys is not { } hotkeys || !hotkeys.Bindings.Any(binding => binding.IsRecording))
        {
            return;
        }

        e.Handled = true;
        if (e.Key == Key.Escape)
        {
            hotkeys.StopRecording();
        }
        else if (!HotkeyKeyMapping.IsModifier(e.Key))
        {
            hotkeys.Record(HotkeyKeyMapping.ToModifiers(e.KeyModifiers), HotkeyKeyMapping.ToVirtualKey(e.Key));
        }
    }
}
