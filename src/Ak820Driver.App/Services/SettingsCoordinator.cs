using System.ComponentModel;
using Ak820Driver.App.Services.Live;
using Ak820Driver.App.Services.Profiles;
using Ak820Driver.App.Services.Screen;
using Ak820Driver.App.ViewModels;
using Ak820Driver.Core.Profiles;
using Ak820Driver.Core.Settings;
using Ak820Driver.Effects.Music;
using Avalonia.Threading;

namespace Ak820Driver.App.Services;

/// <summary>
/// Applies the stored settings at startup and saves them shortly after anything changes,
/// so a crash or power cut loses at most the last half second of tweaks.
/// </summary>
public sealed class SettingsCoordinator
{
    private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(500);

    private readonly SettingsStore store;
    private readonly MusicController music;
    private readonly MainWindowViewModel mainWindow;
    private readonly DispatcherTimer saveTimer;

    public SettingsCoordinator(SettingsStore store, MusicController music, MainWindowViewModel mainWindow)
    {
        this.store = store;
        this.music = music;
        this.mainWindow = mainWindow;
        saveTimer = new DispatcherTimer(SaveDelay, DispatcherPriority.Background, (_, _) => SaveNow());
        saveTimer.Stop();

        music.PropertyChanged += OnSettingChanged;
        mainWindow.PropertyChanged += OnSettingChanged;
        mainWindow.SettingsPage.PropertyChanged += OnSettingChanged;
        mainWindow.LivePage.Live.PropertyChanged += OnLiveChanged;
        mainWindow.LivePage.Pomodoro.PropertyChanged += OnPomodoroChanged;
        mainWindow.SettingsPage.Hotkeys.SettingsChanged += ScheduleSave;
        mainWindow.ScreenPage.NowPlaying.PropertyChanged += OnNowPlayingChanged;
        mainWindow.ScreenPage.PropertyChanged += OnScreenPageChanged;
        mainWindow.MacrosPage.Macros.PropertyChanged += OnMacrosChanged;
        mainWindow.ProfilesPage.Profiles.PropertyChanged += OnProfilesChanged;
    }

    /// <summary>Puts stored music settings into the controller. Music is switched on last.</summary>
    public static void ApplyMusic(MusicSettings settings, MusicController music)
    {
        music.SelectedEffect = music.Effects.FirstOrDefault(effect => effect.Name == settings.Effect) ?? music.Effects[0];
        music.Sensitivity = settings.Sensitivity;
        music.ReleaseMilliseconds = settings.ReleaseMilliseconds;
        music.Brightness = settings.Brightness;
        music.FramesPerSecond = settings.FramesPerSecond is 30 or 60 ? settings.FramesPerSecond : 30;
        music.Palette = MusicPalette.Find(settings.Palette);
        music.Background = Math.Clamp(settings.Background, 0, 1);
        music.IsEnabled = settings.Enabled;
    }

    /// <summary>Saves immediately if a save is pending; call on exit.</summary>
    public void Flush()
    {
        if (saveTimer.IsEnabled)
        {
            SaveNow();
        }
    }

    private void OnSettingChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(MusicController.IsRunning) or nameof(MusicController.ListeningTo) or nameof(MainWindowViewModel.SelectedPage))
        {
            return;
        }

        ScheduleSave();
    }

    private void OnLiveChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is not (nameof(LiveController.IsRunning) or nameof(LiveController.Problem)))
        {
            ScheduleSave();
        }
    }

    private void OnPomodoroChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(PomodoroController.FocusMinutes) or nameof(PomodoroController.BreakMinutes))
        {
            ScheduleSave();
        }
    }

    private void OnNowPlayingChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(NowPlayingController.IsEnabled) or nameof(NowPlayingController.IntervalSeconds))
        {
            ScheduleSave();
        }
    }

    private void OnMacrosChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(MacrosController.Settings))
        {
            ScheduleSave();
        }
    }

    private void OnScreenPageChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(ScreenPageViewModel.LastPicturePath))
        {
            ScheduleSave();
        }
    }

    private void OnProfilesChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(ProfilesController.IsEnabled) or nameof(ProfilesController.Rules))
        {
            ScheduleSave();
        }
    }

    private void ScheduleSave()
    {
        saveTimer.Stop();
        saveTimer.Start();
    }

    private void SaveNow()
    {
        saveTimer.Stop();
        store.Save(Capture());
    }

    /// <summary>Saves the usual lighting, not the one a profile shows for the moment.</summary>
    private AppSettings Capture() => Capture(mainWindow.ProfilesPage.Profiles.UsualSelection);

    private AppSettings Capture(LightingSelection usual) => new(
        mainWindow.IsLightTheme ? "Light" : "Dark",
        mainWindow.SettingsPage.StartWithWindows,
        mainWindow.SettingsPage.StartMinimized,
        new MusicSettings(
            usual.Source == LightingSource.Music,
            usual.MusicEffect,
            music.Sensitivity,
            music.ReleaseMilliseconds,
            music.Brightness,
            music.FramesPerSecond,
            usual.MusicPalette,
            music.Background))
    {
        Hotkeys = mainWindow.SettingsPage.Hotkeys.Settings,
        Live = CaptureLive(mainWindow.LivePage, usual),
        Screen = new ScreenSettings(
            mainWindow.ScreenPage.NowPlaying.IsEnabled,
            mainWindow.ScreenPage.NowPlaying.IntervalSeconds,
            mainWindow.ScreenPage.LastPicturePath,
            mainWindow.ScreenPage.LastPictureFit.ToString()),
        Macros = mainWindow.MacrosPage.Macros.Settings,
        Profiles = mainWindow.ProfilesPage.Profiles.Settings,
    };

    private static LiveSettings CaptureLive(LivePageViewModel page, LightingSelection usual) => new(
        usual.Source == LightingSource.Live,
        usual.LiveMode,
        page.Live.Brightness,
        usual.LivePalette,
        (int)Math.Round(page.Pomodoro.FocusMinutes),
        (int)Math.Round(page.Pomodoro.BreakMinutes));
}
