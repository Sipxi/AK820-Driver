using System.Diagnostics;
using KeyPulse.Core.Audio;
using KeyPulse.Core.Layouts;
using KeyPulse.Core.Lighting;

namespace KeyPulse.Effects.Rendering;

/// <summary>
/// The render loop: on every clock tick it analyzes the latest audio, renders the effect and sends
/// the frame. While the audio is silent it sends nothing, so the keyboard falls back to its own effect.
/// Run it on a dedicated thread; it blocks until cancelled.
/// </summary>
/// <param name="layout">The board.</param>
/// <param name="effect">What to draw.</param>
/// <param name="analyzeLatestAudio">Returns the features of the newest audio, given the time since the last call.</param>
/// <param name="sink">Where frames go.</param>
/// <param name="clock">Frame pacing.</param>
public sealed class MusicRenderLoop(
    KeyboardLayout layout,
    IFrameEffect effect,
    Func<TimeSpan, AudioFeatures> analyzeLatestAudio,
    IFrameSink sink,
    IFrameClock clock)
{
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
            if (audio.IsSilent)
            {
                statistics.SilentFrames++;
                continue;
            }

            sink.Send(effect.Render(new EffectFrameContext(layout, audio, now, elapsed)));
            statistics.RecordSentFrame(frameTimer.Elapsed);
        }

        statistics.Duration = sinceStart.Elapsed;
        return statistics;
    }
}

/// <summary>Counters from a render loop run.</summary>
public sealed class RenderLoopStatistics
{
    /// <summary>Frames rendered and sent.</summary>
    public int SentFrames { get; private set; }

    /// <summary>Ticks skipped because the audio was silent.</summary>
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
