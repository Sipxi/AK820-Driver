using Ak820Driver.App.Services;
using Ak820Driver.App.Services.Hotkeys;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ak820Driver.App.ViewModels;

public sealed partial class SettingsPageViewModel : PageViewModel
{
    [ObservableProperty]
    private bool startWithWindows;

    [ObservableProperty]
    private bool startMinimized;

    public SettingsPageViewModel(bool startWithWindows, bool startMinimized, HotkeyController hotkeys)
        : base("Settings", "⚙")
    {
        this.startWithWindows = startWithWindows;
        this.startMinimized = startMinimized;
        Hotkeys = hotkeys;
    }

    public HotkeyController Hotkeys { get; }

    [RelayCommand]
    private void ResetHotkeys() => Hotkeys.ResetToDefaults();

    partial void OnStartWithWindowsChanged(bool value) => AutostartRegistration.Set(value);
}
