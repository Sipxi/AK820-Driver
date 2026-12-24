using Ak820Driver.App.Services;
using Ak820Driver.App.Services.Hotkeys;
using Ak820Driver.App.Services.Live;
using Ak820Driver.App.Services.Profiles;
using Ak820Driver.App.Services.Screen;
using Ak820Driver.App.ViewModels;
using Ak820Driver.App.Views;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Settings;
using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Screen;
using Ak820Driver.Device.Transport;
using Ak820Driver.Effects;
using Ak820Driver.Effects.Live;
using Ak820Driver.Effects.Music;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Ak820Driver.App;

public sealed class App : Application
{
    private MainWindow? mainWindow;
    private KeyboardService? keyboard;
    private MusicController? music;
    private HotkeyController? hotkeys;
    private LiveController? live;
    private ProfilesController? profiles;
    private SettingsCoordinator? settingsCoordinator;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        CrashLog.Install();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            CopyLegacyData();
            var store = new SettingsStore(AppDataPaths.SettingsFile);
            var settings = store.Load();
            var layout = KnownLayouts.Ak820ProAnsi;
            keyboard = new KeyboardService(new ControlCollectionLocator(new HidSharpCollectionEnumerator()));
            IFrameEffect[] effects = [new SpectrumColumnsEffect(), new BassPulseEffect(), new BeatRippleEffect(), new CenterVuEffect(), new SparkleEffect()];
            music = new MusicController(keyboard, layout, effects);
            SettingsCoordinator.ApplyMusic(settings.Music, music);

            var startsWithWindows = AutostartRegistration.IsEnabled();
            if (startsWithWindows)
            {
                // Points the startup entry at this executable in case the app was moved or updated.
                AutostartRegistration.Set(true);
            }

            var pomodoro = new PomodoroController(new PomodoroTimer(TimeProvider.System), settings.Live);
            live = new LiveController(keyboard, music, layout, LiveModes.Create(layout, pomodoro.Timer), settings.Live);
            var livePage = new LivePageViewModel(live, pomodoro, keyboard);
            profiles = new ProfilesController(music, live, TimeProvider.System, settings.Profiles);
            var profilesPage = new ProfilesPageViewModel(profiles, ProfileLightingOption.Create(EffectOption.Describe(effects), live.Modes));
            hotkeys = new HotkeyController(music, settings.Hotkeys);
            var settingsPage = new SettingsPageViewModel(startsWithWindows, settings.StartMinimized, hotkeys);
            var sessionBackup = new SessionBackup(new BackupStore(AppDataPaths.BackupDirectory));
            var lighting = new LightingController(keyboard, music, sessionBackup);
            var devicePage = new DevicePageViewModel(keyboard, new ScreenClockController(keyboard, TimeProvider.System));
            var wiredScreen = CreateWiredScreen();
            var nowPlaying = new NowPlayingController(wiredScreen, keyboard, new MediaSessionReader(), TimeProvider.System, settings.Screen);
            var screenPage = new ScreenPageViewModel(new WiredScreenWatcher(wiredScreen, keyboard), nowPlaying, settings.Screen);
            var keys = new KeysController(keyboard, sessionBackup);
            var macros = new MacrosController(keyboard, sessionBackup, settings.Macros);
            var keysPage = new KeysPageViewModel(keys, macros, keyboard, layout);
            var macrosPage = new MacrosPageViewModel(macros, keys, keyboard, layout);
            var mainViewModel = new MainWindowViewModel(keyboard, music, lighting, livePage, profilesPage, keysPage, macrosPage, screenPage, devicePage, settingsPage, isLightTheme: settings.Theme == "Light");
            settingsCoordinator = new SettingsCoordinator(store, music, mainViewModel);

            mainWindow = new MainWindow { DataContext = mainViewModel };
            if (TrayIcon.GetIcons(this) is [var trayIcon, ..])
            {
                trayIcon.Menu = TrayMenuBuilder.Build(music, mainViewModel.MusicPage.EffectOptions, ShowMainWindow, Quit);
            }

            var startHidden = settings.StartMinimized || desktop.Args?.Contains(AutostartRegistration.MinimizedArgument) == true;
            if (!startHidden)
            {
                mainWindow.Show();
            }

            desktop.Exit += (_, _) => ShutDownServices();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static WiredScreen CreateWiredScreen()
    {
        var enumerator = new HidSharpCollectionEnumerator();
        return new WiredScreen(new ControlCollectionLocator(enumerator), new ScreenCollectionLocator(enumerator), new GuardedHidTransportOpener(NullPacketLog.Instance));
    }

    private static void CopyLegacyData()
    {
        try
        {
            if (LegacyDataMigration.CopyIfNeeded(AppDataPaths.LegacyRoot, AppDataPaths.Root))
            {
                AppLog.Write($"Copied settings and backups from {AppDataPaths.LegacyRoot}");
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            AppLog.Write($"Could not copy data from {AppDataPaths.LegacyRoot}: {exception.Message}");
        }
    }

    private void ShutDownServices()
    {
        settingsCoordinator?.Flush();
        profiles?.Dispose();
        hotkeys?.Dispose();
        live?.Dispose();
        music?.Dispose();
        keyboard?.Dispose();
    }

    private void OnTrayIconClicked(object? sender, EventArgs eventArgs) => ShowMainWindow();

    private void Quit()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            mainWindow?.AllowClose();
            desktop.Shutdown();
        }
    }

    private void ShowMainWindow()
    {
        if (mainWindow is null)
        {
            return;
        }

        mainWindow.Show();
        mainWindow.WindowState = WindowState.Normal;
        mainWindow.Activate();
    }
}
