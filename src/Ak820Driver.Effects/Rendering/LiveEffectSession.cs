using System.Diagnostics;
using Ak820Driver.Core.Audio;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Music;

namespace Ak820Driver.Effects.Rendering;

/// <summary>
/// Streams an effect that does not need audio (such as screen colors or key ripples) to the keyboard on its own
/// thread at a fixed frame rate, until stopped.
/// </summary>
public sealed class LiveEffectSession : IDisposable
{
    private readonly KeyboardLayout layout;
    private readonly IFrameEffect effect;
    private readonly IFrameSink sink;
    private readonly HighResolutionFrameClock clock;
    private readonly CancellationTokenSource stop = new();
    private Task? running;
    private double brightness = 1;
    private MusicPalette palette = MusicPalette.Classic;

    /// <param name="layout">The board.</param>
    /// <param name="effect">What to draw.</param>
    /// <param name="sink">Where frames go.</param>
    /// <param name="framesPerSecond">Render rate.</param>
    public LiveEffectSession(KeyboardLayout layout, IFrameEffect effect, IFrameSink sink, int framesPerSecond)
    {
        this.layout = layout;
        this.effect = effect;
        this.sink = sink;
        clock = new HighResolutionFrameClock(framesPerSecond);
    }

    /// <summary>Raised from a worker thread when sending fails, e.g. the dongle was unplugged.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Raised on the render thread with every frame sent.</summary>
    public event Action<RgbColor[]>? FrameRendered;

    /// <summary>Overall brightness, 0..1; safe to change from another thread.</summary>
    public double Brightness
    {
        get => Volatile.Read(ref brightness);
        set => Volatile.Write(ref brightness, Math.Clamp(value, 0, 1));
    }

    /// <summary>Colors for effects that use a palette; safe to change from another thread.</summary>
    public MusicPalette Palette
    {
        get => Volatile.Read(ref palette);
        set => Volatile.Write(ref palette, value ?? throw new ArgumentNullException(nameof(value)));
    }

    /// <summary>Starts the render thread.</summary>
    public void Start()
    {
        if (running is not null)
        {
            return;
        }

        running = Task.Factory.StartNew(Run, stop.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        running.ContinueWith(
            task => Failed?.Invoke(task.Exception!.GetBaseException()),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted,
            TaskScheduler.Default);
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
            // Already reported through Failed.
        }

        clock.Dispose();
        stop.Dispose();
    }

    private void Run()
    {
        var sinceStart = Stopwatch.StartNew();
        var previousFrameAt = TimeSpan.Zero;
        var noAudio = AudioFeatures.Silence(0);
        while (clock.WaitForNextFrame(stop.Token))
        {
            var now = sinceStart.Elapsed;
            var frame = effect.Render(new EffectFrameContext(layout, noAudio, now, now - previousFrameAt, Palette));
            previousFrameAt = now;

            var factor = Brightness;
            if (factor < 1)
            {
                frame = Array.ConvertAll(frame, color => color.Scale(factor));
            }

            sink.Send(frame);
            FrameRendered?.Invoke(frame);
        }
    }
}
