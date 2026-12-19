using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;

namespace KeyPulse.App.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty]
    private PageViewModel selectedPage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ThemeSwitchGlyph))]
    private bool isLightTheme;

    public MainWindowViewModel()
    {
        Pages = [new MusicPageViewModel(), new LightingPageViewModel(), new DevicePageViewModel()];
        selectedPage = Pages[0];
    }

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
