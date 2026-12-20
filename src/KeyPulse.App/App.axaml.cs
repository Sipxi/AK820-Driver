using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using KeyPulse.App.Services;
using KeyPulse.App.ViewModels;
using KeyPulse.App.Views;
using KeyPulse.Core.Layouts;
using KeyPulse.Core.Settings;
using KeyPulse.Device.Backup;
using KeyPulse.Device.Discovery;
using KeyPulse.Effects;
using KeyPulse.Effects.Music;

namespace KeyPulse.App;

public sealed class App : Application
{
    private MainWindow? mainWindow;
    private KeyboardService? keyboard;
    private MusicController? music;
    private TypingLightingController? typing;
    private SettingsCoordinator? settingsCoordinator;

    private static string SettingsPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeyPulse", "settings.json");

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        CrashLog.Install();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var store = new SettingsStore(SettingsPath);
            var settings = store.Load();
            var layout = KnownLayouts.Ak820ProAnsi;
            keyboard = new KeyboardService(new ControlCollectionLocator(new HidSharpCollectionEnumerator()));
            IFrameEffect[] effects = [new SpectrumColumnsEffect(), new BassPulseEffect(), new BeatRippleEffect(), new CenterVuEffect(), new SparkleEffect()];
            music = new MusicController(keyboard, layout, effects);
            SettingsCoordinator.ApplyMusic(settings.Music, music);

            var startsWithWindows = AutostartRegistration.IsEnabled();
            if (startsWithWindows)
            {
                // Points the startup entry at this executable in case KeyPulse was moved or updated.
                AutostartRegistration.Set(true);
            }

            var settingsPage = new SettingsPageViewModel(startsWithWindows, settings.StartMinimized);
            var backupDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeyPulse", "backups");
            var lighting = new LightingController(keyboard, music, new BackupStore(backupDirectory));
            typing = new TypingLightingController(keyboard, music, lighting, layout) { IsEnabled = settings.DarkOnPress };
            var mainViewModel = new MainWindowViewModel(keyboard, music, lighting, typing, settingsPage, isLightTheme: settings.Theme == "Light");
            settingsCoordinator = new SettingsCoordinator(store, music, typing, mainViewModel);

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

    private void ShutDownServices()
    {
        settingsCoordinator?.Flush();
        typing?.Dispose();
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
