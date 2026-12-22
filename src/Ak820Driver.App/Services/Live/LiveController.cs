using System.ComponentModel;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Core.Settings;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Streaming;
using Ak820Driver.Effects.Music;
using Ak820Driver.Effects.Rendering;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services.Live;

/// <summary>
/// Streams the selected live mode while live lighting is on and the keyboard is connected. Only one
/// thing can stream at a time, so switching this on switches music off and the other way round.
/// Lives on the UI thread.
/// </summary>
public sealed partial class LiveController : ObservableObject, IDisposable
{
    private const double MinimumBrightness = 0.1;

    private readonly KeyboardService keyboard;
    private readonly MusicController music;
    private LiveEffectSession? session;
    private IDisposable? source;
    private RgbColor[]? latestFrame;
    private bool previewUpdatePending;

    [ObservableProperty]
    private bool isEnabled;

    [ObservableProperty]
    private bool isRunning;

    [ObservableProperty]
    private LiveMode selectedMode;

    [ObservableProperty]
    private double brightness;

    [ObservableProperty]
    private MusicPalette palette;

    [ObservableProperty]
    private string problem = string.Empty;

    public LiveController(KeyboardService keyboard, MusicController music, KeyboardLayout layout, IReadOnlyList<LiveMode> modes, LiveSettings settings)
    {
        this.keyboard = keyboard;
        this.music = music;
        Layout = layout;
        Modes = modes;
        selectedMode = modes.FirstOrDefault(mode => mode.Name == settings.Mode) ?? modes[0];
        brightness = Math.Clamp(settings.Brightness, MinimumBrightness, 1);
        palette = MusicPalette.Find(settings.Palette);
        isEnabled = settings.Enabled && !music.IsEnabled;
        keyboard.Connected += _ => Restart();
        keyboard.Disconnected += Stop;
        music.PropertyChanged += OnMusicChanged;
    }

    /// <summary>Raised on the UI thread with the newest frame, or null when nothing is streamed.</summary>
    public event Action<RgbColor[]?>? PreviewUpdated;

    public IReadOnlyList<LiveMode> Modes { get; }

    public KeyboardLayout Layout { get; }

    public void Dispose() => Stop();

    partial void OnIsEnabledChanged(bool value)
    {
        if (value)
        {
            music.IsEnabled = false;
        }

        Restart();
    }

    partial void OnSelectedModeChanged(LiveMode value) => Restart();

    partial void OnBrightnessChanged(double value)
    {
        if (session is not null)
        {
            session.Brightness = value;
        }
    }

    partial void OnPaletteChanged(MusicPalette value)
    {
        if (session is not null)
        {
            session.Palette = value;
        }
    }

    private void OnMusicChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName == nameof(MusicController.IsEnabled) && music.IsEnabled)
        {
            IsEnabled = false;
        }
    }

    private void Restart()
    {
        Stop();
        Problem = string.Empty;
        if (IsEnabled && keyboard.Connection is { } connection)
        {
            Start(connection);
        }
    }

    private void Start(LiveStreamConnection connection)
    {
        LiveModeRun run;
        try
        {
            run = SelectedMode.Start();
        }
        catch (Win32Exception exception)
        {
            AppLog.Write($"Live mode {SelectedMode.Name} could not start: {exception.Message}");
            Problem = $"This mode could not start: {exception.Message}";
            return;
        }

        var started = new LiveEffectSession(Layout, run.Effect, connection.CreateFrameSink(Layout, TimeProvider.System), SelectedMode.FramesPerSecond)
        {
            Brightness = Brightness,
            Palette = Palette,
        };
        started.FrameRendered += OnFrameRendered;
        started.Failed += exception => Dispatcher.UIThread.Post(() => OnFailed(started, exception));
        session = started;
        source = run.Source;
        started.Start();
        IsRunning = true;
        AppLog.Write($"Live mode started: {SelectedMode.Name}, {SelectedMode.FramesPerSecond} FPS");
    }

    private void OnFailed(LiveEffectSession failedSession, Exception exception)
    {
        if (session != failedSession)
        {
            return;
        }

        AppLog.Write($"Live stream failed: {exception.Message}");
        Stop();
        keyboard.ReportConnectionLost();
    }

    private void Stop()
    {
        if (session is null)
        {
            return;
        }

        session.FrameRendered -= OnFrameRendered;
        session.Dispose();
        session = null;
        source?.Dispose();
        source = null;
        IsRunning = false;
        AppLog.Write("Live mode stopped");
        PreviewUpdated?.Invoke(null);
    }

    // Render thread: keep only the newest frame and post one UI update at a time.
    private void OnFrameRendered(RgbColor[] frame)
    {
        latestFrame = frame;
        if (previewUpdatePending)
        {
            return;
        }

        previewUpdatePending = true;
        Dispatcher.UIThread.Post(() =>
        {
            previewUpdatePending = false;
            PreviewUpdated?.Invoke(IsRunning ? latestFrame : null);
        });
    }
}
