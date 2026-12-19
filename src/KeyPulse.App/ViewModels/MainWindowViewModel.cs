using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using KeyPulse.App.Services;

namespace KeyPulse.App.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty]
    private PageViewModel selectedPage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ThemeSwitchGlyph))]
    private bool isLightTheme;

    public MainWindowViewModel(KeyboardService keyboard, MusicController music)
    {
        Keyboard = keyboard;
        Pages = [new MusicPageViewModel(music, keyboard), new LightingPageViewModel(), new DevicePageViewModel(keyboard)];
        selectedPage = Pages[0];
    }

    public KeyboardService Keyboard { get; }

    public IReadOnlyList<PageViewModel> Pages { get; }

    /// <summary>Shows what the switch turns on: a sun in dark mode, a moon in light mode.</summary>
    public string ThemeSwitchGlyph => IsLightTheme ? "☾" : "☀";

    partial void OnIsLightThemeChanged(bool value)
    {
        if (Application.Current is { } application)
        {
            application.RequestedThemeVariant = value ? ThemeVariant.Light : ThemeVariant.Dark;
        }
    }
}
