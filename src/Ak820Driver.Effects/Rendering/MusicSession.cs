using System.Runtime.Versioning;
using Ak820Driver.Audio.Capture;
using Ak820Driver.Core.Audio;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Music;

namespace Ak820Driver.Effects.Rendering;

/// <summary>
/// Everything needed to light the keyboard to the music: loopback capture, analysis, the effect and
/// the render loop on its own thread. Effect, tuning and brightness can change while it runs.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class MusicSession : IDisposable
{
    /// <summary>Spectrum bands the analyzer produces.</summary>
    public const int BandCount = 16;

    private const int HistoryCapacity = 1 << 15;

    private readonly LoopbackCapture capture;
    private readonly LatestAudioAnalysis analysis;
    private readonly HighResolutionFrameClock clock;
    private readonly MusicRenderLoop loop;
    private readonly SilenceTransition transition;
    private readonly CancellationTokenSource stop = new();
    private Task<RenderLoopStatistics>? running;

    /// <param name="layout">The board.</param>
    /// <param name="sink">Where frames go.</param>
    /// <param name="restingFrame">What the keyboard shows by itself, to fade to in silence.</param>
    /// <param name="effect">The first effect.</param>
    /// <param name="framesPerSecond">Render rate.</param>
    public MusicSession(KeyboardLayout layout, IFrameSink sink, IReadOnlyList<RgbColor> restingFrame, IFrameEffect effect, int framesPerSecond)
    {
        var history = new SampleHistory(HistoryCapacity);
        capture = new LoopbackCapture(history);
        capture.DeviceStarted += deviceName => DeviceStarted?.Invoke(deviceName);
        analysis = new LatestAudioAnalysis(history, BandCount, framesPerSecond);
        clock = new HighResolutionFrameClock(framesPerSecond);
        transition = SilenceTransition.WithDefaults(restingFrame);
        loop = new MusicRenderLoop(layout, effect, analysis.Analyze, sink, clock, transition);
        loop.FrameRendered += (frame, audio) => FrameRendered?.Invoke(frame, audio);
    }

    /// <summary>Raised when capture starts on an output device, with its name.</summary>
    public event Action<string>? DeviceStarted;

    /// <summary>Raised on the render thread after each tick with the sent frame (null when nothing) and the audio.</summary>
    public event Action<RgbColor[]?, AudioFeatures>? FrameRendered;

    /// <summary>Raised from a worker thread when the render loop stops on an error, e.g. the dongle was unplugged.</summary>
    public event Action<Exception>? Failed;

    /// <summary>The effect being drawn.</summary>
    public IFrameEffect Effect
    {
        get => loop.Effect;
        set => loop.Effect = value;
    }

    /// <summary>Analyzer sensitivity and release.</summary>
    public AnalyzerTuning Tuning
    {
        get => analysis.Tuning;
        set => analysis.Tuning = value;
    }

    /// <summary>What the keyboard shows by itself; update it after changing the stored effect.</summary>
    public IReadOnlyList<RgbColor> RestingFrame
    {
        get => transition.RestingFrame;
        set => transition.RestingFrame = value;
    }

    /// <summary>Colors the effects draw with.</summary>
    public MusicPalette Palette
    {
        get => loop.Palette;
        set => loop.Palette = value;
    }

    /// <summary>Glow of keys the effect leaves dark, 0..1.</summary>
    public double Background
    {
        get => loop.Background;
        set => loop.Background = value;
    }

    /// <summary>Effect brightness, 0..1.</summary>
    public double Brightness
    {
        get => loop.Brightness;
        set => loop.Brightness = value;
    }

    /// <summary>Starts capture and the render thread.</summary>
    public void Start()
    {
        if (running is not null)
        {
            return;
        }

        capture.Start();
        running = Task.Factory.StartNew(() => loop.Run(stop.Token), stop.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        running.ContinueWith(
            task => Failed?.Invoke(task.Exception!.GetBaseException()),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted,
            TaskScheduler.Default);
    }

    /// <summary>Stops the render thread; the keyboard falls back to its own effect.</summary>
    /// <returns>What the run did, or null when it never started.</returns>
    public async Task<RenderLoopStatistics?> StopAsync()
    {
        if (running is null)
        {
            return null;
        }

        await stop.CancelAsync().ConfigureAwait(false);
        return await running.ConfigureAwait(false);
    }

    /// <summary>Stops when the token is cancelled, then returns the run statistics.</summary>
    /// <param name="cancellationToken">Ends the session.</param>
    /// <returns>What the run did.</returns>
    public async Task<RenderLoopStatistics?> RunUntilCancelledAsync(CancellationToken cancellationToken)
    {
        Start();
        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }

        return await StopAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        stop.Cancel();
        try
        {
            running?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // The loop already failed (e.g. the dongle was unplugged); StopAsync reports that error.
        }

        capture.Dispose();
        clock.Dispose();
        stop.Dispose();
    }
}
