using System.Diagnostics;
using Ak820Driver.Core.Audio;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Music;

namespace Ak820Driver.Effects.Rendering;

/// <summary>
/// The render loop: on every clock tick it analyzes the latest audio, renders the effect and sends
/// the frame. When the audio goes silent it fades back to the keyboard's resting lighting and then
/// sends nothing, so the keyboard shows its own effect. Run it on a dedicated thread; it blocks until cancelled.
/// </summary>
/// <param name="layout">The board.</param>
/// <param name="effect">What to draw.</param>
/// <param name="analyzeLatestAudio">Returns the features of the newest audio, given the time since the last call.</param>
/// <param name="sink">Where frames go.</param>
/// <param name="clock">Frame pacing.</param>
/// <param name="transition">Fades between music and the keyboard's resting lighting.</param>
public sealed class MusicRenderLoop(
    KeyboardLayout layout,
    IFrameEffect effect,
    Func<TimeSpan, AudioFeatures> analyzeLatestAudio,
    IFrameSink sink,
    IFrameClock clock,
    SilenceTransition transition)
{
    private double brightness = 1;
    private double background;
    private IFrameEffect currentEffect = effect;
    private MusicPalette palette = MusicPalette.Classic;

    /// <summary>Raised on the render thread after each tick with what was sent (null when nothing) and the audio.</summary>
    public event Action<RgbColor[]?, AudioFeatures>? FrameRendered;

    /// <summary>Colors the effects draw with; safe to replace from another thread.</summary>
    public MusicPalette Palette
    {
        get => Volatile.Read(ref palette);
        set => Volatile.Write(ref palette, value ?? throw new ArgumentNullException(nameof(value)));
    }

    /// <summary>Glow of keys the effect leaves dark, 0..1, in the palette's background color.</summary>
    public double Background
    {
        get => Volatile.Read(ref background);
        set => Volatile.Write(ref background, Math.Clamp(value, 0, 1));
    }

    /// <summary>The effect being drawn; safe to replace from another thread.</summary>
    public IFrameEffect Effect
    {
        get => Volatile.Read(ref currentEffect);
        set => Volatile.Write(ref currentEffect, value ?? throw new ArgumentNullException(nameof(value)));
    }

    /// <summary>Overall brightness of the effect, 0..1; safe to change from another thread.</summary>
    public double Brightness
    {
        get => Volatile.Read(ref brightness);
        set => Volatile.Write(ref brightness, Math.Clamp(value, 0, 1));
    }

    /// <summary>Runs until cancelled.</summary>
    /// <param name="cancellationToken">Stops the loop.</param>
    /// <returns>What the run did.</returns>
    public RenderLoopStatistics Run(CancellationToken cancellationToken)
    {
        var sinceStart = Stopwatch.StartNew();
        var frameTimer = new Stopwatch();
        var previousFrameAt = TimeSpan.Zero;
        var statistics = new RenderLoopStatistics();

        while (clock.WaitForNextFrame(cancellationToken))
        {
            var now = sinceStart.Elapsed;
            var elapsed = now - previousFrameAt;
            previousFrameAt = now;

            frameTimer.Restart();
            var audio = analyzeLatestAudio(elapsed);
            var currentEffect = Effect;
            var context = new EffectFrameContext(layout, audio, now, elapsed, Palette, Background);
            var effectFrame = audio.IsSilent ? null : Dimmed(WithBackground(currentEffect.Render(context), currentEffect));
            statistics.SilentFrames += audio.IsSilent ? 1 : 0;

            var frame = transition.NextFrame(effectFrame, elapsed);
            if (frame is not null)
            {
                sink.Send(frame);
                statistics.RecordSentFrame(frameTimer.Elapsed);
            }

            FrameRendered?.Invoke(frame, audio);
        }

        statistics.Duration = sinceStart.Elapsed;
        return statistics;
    }

    private RgbColor[] WithBackground(RgbColor[] frame, IFrameEffect drawnBy)
    {
        var level = Background;
        if (level <= 0 || drawnBy is IDrawsOwnBackground || Palette.Background is not { } backgroundColor)
        {
            return frame;
        }

        var glow = backgroundColor.Scale(level);
        return Array.ConvertAll(frame, color => new RgbColor(
            Math.Max(color.Red, glow.Red), Math.Max(color.Green, glow.Green), Math.Max(color.Blue, glow.Blue)));
    }

    private RgbColor[] Dimmed(RgbColor[] frame)
    {
        var factor = Brightness;
        if (factor >= 1)
        {
            return frame;
        }

        return Array.ConvertAll(frame, color => color.Scale(factor));
    }
}

/// <summary>Counters from a render loop run.</summary>
public sealed class RenderLoopStatistics
{
    /// <summary>Frames rendered and sent.</summary>
    public int SentFrames { get; private set; }

    /// <summary>Ticks on which the audio was silent (frames may still be sent while fading out).</summary>
    public int SilentFrames { get; internal set; }

    /// <summary>Longest analyze + render + send time of one frame.</summary>
    public TimeSpan SlowestFrame { get; private set; }

    /// <summary>Wall time of the run.</summary>
    public TimeSpan Duration { get; internal set; }

    internal void RecordSentFrame(TimeSpan frameTime)
    {
        SentFrames++;
        SlowestFrame = frameTime > SlowestFrame ? frameTime : SlowestFrame;
    }

    /// <inheritdoc />
    public override string ToString() =>
        $"{SentFrames} frames sent, {SilentFrames} silent ticks, {Duration.TotalSeconds:F1} s, slowest frame {SlowestFrame.TotalMilliseconds:F1} ms";
}
