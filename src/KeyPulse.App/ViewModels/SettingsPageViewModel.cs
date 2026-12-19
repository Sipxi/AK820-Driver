using CommunityToolkit.Mvvm.ComponentModel;
using KeyPulse.App.Services;

namespace KeyPulse.App.ViewModels;

public sealed partial class SettingsPageViewModel : PageViewModel
{
    [ObservableProperty]
    private bool startWithWindows;

    [ObservableProperty]
    private bool startMinimized;

    public SettingsPageViewModel(bool startWithWindows, bool startMinimized)
        : base("Settings", "⚙")
    {
        this.startWithWindows = startWithWindows;
        this.startMinimized = startMinimized;
    }

    partial void OnStartWithWindowsChanged(bool value) => AutostartRegistration.Set(value);
}
