using Ak820Driver.App.Services;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty]
    private PageViewModel selectedPage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ThemeSwitchGlyph))]
    private bool isLightTheme;

    public MainWindowViewModel(KeyboardService keyboard, MusicController music, LightingController lighting, LivePageViewModel livePage, ProfilesPageViewModel profilesPage, KeysPageViewModel keysPage, MacrosPageViewModel macrosPage, ScreenPageViewModel screenPage, DevicePageViewModel devicePage, SettingsPageViewModel settingsPage, bool isLightTheme)
    {
        Keyboard = keyboard;
        SettingsPage = settingsPage;
        LivePage = livePage;
        ProfilesPage = profilesPage;
        ScreenPage = screenPage;
        MacrosPage = macrosPage;
        MusicPage = new MusicPageViewModel(music, keyboard);
        Pages = [MusicPage, livePage, new LightingPageViewModel(lighting, music, livePage.Live, keyboard), profilesPage, keysPage, macrosPage, screenPage, devicePage, settingsPage];
        selectedPage = Pages[0];
        IsLightTheme = isLightTheme;
    }

    public MusicPageViewModel MusicPage { get; }

    public LivePageViewModel LivePage { get; }

    public ProfilesPageViewModel ProfilesPage { get; }

    public ScreenPageViewModel ScreenPage { get; }

    public MacrosPageViewModel MacrosPage { get; }

    public SettingsPageViewModel SettingsPage { get; }

    public KeyboardService Keyboard { get; }

    public IReadOnlyList<PageViewModel> Pages { get; }

    /// <summary>Shows what the switch turns on: a sun in dark mode, a moon in light mode.</summary>
    public string ThemeSwitchGlyph => IsLightTheme ? "☾" : "☀";

    partial void OnSelectedPageChanged(PageViewModel? oldValue, PageViewModel newValue)
    {
        oldValue?.OnHidden();
        newValue.OnShown();
    }

    partial void OnIsLightThemeChanged(bool value)
    {
        if (Application.Current is { } application)
        {
            application.RequestedThemeVariant = value ? ThemeVariant.Light : ThemeVariant.Dark;
        }
    }
}
