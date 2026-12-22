using Ak820Driver.Core.Audio;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Streaming;
using Ak820Driver.Effects;
using Ak820Driver.Effects.Music;
using Ak820Driver.Effects.Rendering;
using Ak820Driver.Protocol.Commands;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services;

/// <summary>
/// Runs the music session while music mode is on and the keyboard is connected, restarts it after a
/// reconnect, and passes setting changes to the running session. Lives on the UI thread.
/// </summary>
public sealed partial class MusicController : ObservableObject, IDisposable
{
    private const double MinimumBrightness = 0.1;

    private readonly KeyboardService keyboard;
    private readonly KeyboardLayout layout;
    private MusicSession? session;
    private bool previewUpdatePending;
    private RgbColor[]? latestFrame;
    private AudioFeatures latestAudio = AudioFeatures.Silence(MusicSession.BandCount);

    [ObservableProperty]
    private bool isEnabled;

    [ObservableProperty]
    private bool isRunning;

    [ObservableProperty]
    private IFrameEffect selectedEffect;

    [ObservableProperty]
    private double sensitivity = AnalyzerTuning.Default.Sensitivity;

    [ObservableProperty]
    private double releaseMilliseconds = AnalyzerTuning.Default.Release.TotalMilliseconds;

    [ObservableProperty]
    private double brightness = 1;

    [ObservableProperty]
    private int framesPerSecond = 30;

    [ObservableProperty]
    private MusicPalette palette = MusicPalette.Classic;

    [ObservableProperty]
    private double background;

    [ObservableProperty]
    private string listeningTo = string.Empty;

    public MusicController(KeyboardService keyboard, KeyboardLayout layout, IReadOnlyList<IFrameEffect> effects)
    {
        this.keyboard = keyboard;
        this.layout = layout;
        Effects = effects;
        selectedEffect = effects[0];
        keyboard.Connected += _ => RestartIfEnabled();
        keyboard.Disconnected += StopSession;
    }

    /// <summary>Raised on the UI thread at most once per rendered frame for the preview.</summary>
    public event Action<RgbColor[]?, AudioFeatures>? PreviewUpdated;

    public IReadOnlyList<IFrameEffect> Effects { get; }

    public KeyboardLayout Layout => layout;

    public void Dispose() => StopSession();

    public void SelectNextEffect() => SelectedEffect = NextAfter(Effects, SelectedEffect);

    public void SelectNextPalette() => Palette = NextAfter(MusicPalette.All, Palette);

    /// <summary>Changes the brightness by a step, within the range of the brightness slider.</summary>
    public void AdjustBrightness(double step) => Brightness = Math.Clamp(Math.Round(Brightness + step, 2), MinimumBrightness, 1);

    /// <summary>Tells a running session what the keyboard now shows by itself, so silence fades to it.</summary>
    public void UpdateRestingLighting(LedEffect storedEffect, IReadOnlyList<RgbColor> customColorsByLedIndex)
    {
        if (session is not null)
        {
            session.RestingFrame = RestingLighting.FrameFor(storedEffect, layout, customColorsByLedIndex);
        }
    }

    partial void OnIsEnabledChanged(bool value) => RestartIfEnabled();

    partial void OnSelectedEffectChanged(IFrameEffect value)
    {
        if (session is not null)
        {
            session.Effect = value;
        }
    }

    partial void OnSensitivityChanged(double value) => ApplyTuning();

    partial void OnReleaseMillisecondsChanged(double value) => ApplyTuning();

    partial void OnBrightnessChanged(double value)
    {
        if (session is not null)
        {
            session.Brightness = value;
        }
    }

    partial void OnFramesPerSecondChanged(int value) => RestartIfEnabled();

    partial void OnPaletteChanged(MusicPalette value)
    {
        if (session is not null)
        {
            session.Palette = value;
        }
    }

    partial void OnBackgroundChanged(double value)
    {
        if (session is not null)
        {
            session.Background = value;
        }
    }

    private static T NextAfter<T>(IReadOnlyList<T> items, T current)
        where T : class
    {
        var position = items.TakeWhile(item => !ReferenceEquals(item, current)).Count();
        return items[(position + 1) % items.Count];
    }

    private AnalyzerTuning Tuning => new(Sensitivity, TimeSpan.FromMilliseconds(ReleaseMilliseconds));

    private void ApplyTuning()
    {
        if (session is not null)
        {
            session.Tuning = Tuning;
        }
    }

    private async void RestartIfEnabled()
    {
        StopSession();
        if (!IsEnabled || keyboard.Connection is not { } connection)
        {
            return;
        }

        try
        {
            var storedEffect = await connection.ReadStoredEffectAsync(CancellationToken.None);
            var customColors = storedEffect.Mode == LightingModeCatalog.CustomModeId
                ? await new CustomLedDataWriter(connection.Client, new KeyboardQueries(connection.Client)).ReadAsync(CancellationToken.None)
                : null;
            if (!IsEnabled || keyboard.Connection != connection || session is not null)
            {
                return;
            }

            StartSession(connection, RestingLighting.FrameFor(storedEffect, layout, customColors));
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException)
        {
            keyboard.ReportConnectionLost();
        }
    }

    private void StartSession(LiveStreamConnection connection, RgbColor[] restingFrame)
    {
        session = new MusicSession(layout, connection.CreateFrameSink(layout, TimeProvider.System), restingFrame, SelectedEffect, FramesPerSecond)
        {
            Tuning = Tuning,
            Brightness = Brightness,
            Palette = Palette,
            Background = Background,
        };
        session.DeviceStarted += deviceName => Dispatcher.UIThread.Post(() => ListeningTo = deviceName);
        session.FrameRendered += OnFrameRendered;
        session.Failed += exception => Dispatcher.UIThread.Post(() =>
        {
            AppLog.Write($"Music stream failed: {exception.Message}");
            StopSession();
            keyboard.ReportConnectionLost();
        });
        session.Start();
        IsRunning = true;
        AppLog.Write($"Music started: effect {SelectedEffect.Name}, {FramesPerSecond} FPS");
    }

    private void StopSession()
    {
        if (session is null)
        {
            return;
        }

        session.FrameRendered -= OnFrameRendered;
        session.Dispose();
        AppLog.Write("Music stopped");
        session = null;
        IsRunning = false;
        ListeningTo = string.Empty;
        PreviewUpdated?.Invoke(null, AudioFeatures.Silence(MusicSession.BandCount));
    }

    // Render thread: keep only the newest frame and post one UI update at a time.
    private void OnFrameRendered(RgbColor[]? frame, AudioFeatures audio)
    {
        latestFrame = frame;
        latestAudio = audio;
        if (previewUpdatePending)
        {
            return;
        }

        previewUpdatePending = true;
        Dispatcher.UIThread.Post(() =>
        {
            previewUpdatePending = false;
            PreviewUpdated?.Invoke(latestFrame, latestAudio);
        });
    }
}
