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

    public MainWindowViewModel(KeyboardService keyboard, MusicController music, LightingController lighting, TypingLightingController typing, SettingsPageViewModel settingsPage, bool isLightTheme)
    {
        Keyboard = keyboard;
        SettingsPage = settingsPage;
        MusicPage = new MusicPageViewModel(music, keyboard);
        Pages = [MusicPage, new LightingPageViewModel(lighting, music, typing, keyboard), new DevicePageViewModel(keyboard), settingsPage];
        selectedPage = Pages[0];
        IsLightTheme = isLightTheme;
    }

    public MusicPageViewModel MusicPage { get; }

    public SettingsPageViewModel SettingsPage { get; }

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
