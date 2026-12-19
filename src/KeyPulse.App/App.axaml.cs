using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using KeyPulse.App.Services;
using KeyPulse.App.ViewModels;
using KeyPulse.Core.Layouts;
using KeyPulse.Device.Discovery;
using KeyPulse.Effects;
using KeyPulse.Effects.Music;
using KeyPulse.App.Views;

namespace KeyPulse.App;

public sealed class App : Application
{
    private MainWindow? mainWindow;
    private KeyboardService? keyboard;
    private MusicController? music;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var layout = KeyboardLayout.Load(Path.Combine(AppContext.BaseDirectory, "layouts", "ak820pro-ansi.json"));
            keyboard = new KeyboardService(new ControlCollectionLocator(new HidSharpCollectionEnumerator()));
            IFrameEffect[] effects = [new SpectrumColumnsEffect(), new BassPulseEffect(), new BeatRippleEffect(), new CenterVuEffect(), new SparkleEffect()];
            music = new MusicController(keyboard, layout, effects);

            mainWindow = new MainWindow { DataContext = new MainWindowViewModel(keyboard, music) };
            desktop.MainWindow = mainWindow;
            desktop.Exit += (_, _) => ShutDownServices();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void ShutDownServices()
    {
        music?.Dispose();
        keyboard?.Dispose();
    }

    private void OnTrayIconClicked(object? sender, EventArgs eventArgs) => ShowMainWindow();

    private void OnShowWindowClicked(object? sender, EventArgs eventArgs) => ShowMainWindow();

    private void OnQuitClicked(object? sender, EventArgs eventArgs)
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
        mainWindow.WindowState = Avalonia.Controls.WindowState.Normal;
        mainWindow.Activate();
    }
}
