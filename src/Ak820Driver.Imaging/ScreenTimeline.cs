using Ak820Driver.Protocol.Screen;

namespace Ak820Driver.Imaging;

/// <summary>One frame that goes to the keyboard: which source frame it shows and for how long.</summary>
/// <param name="SourceIndex">Index of the frame in the source animation.</param>
/// <param name="Delay">How long it stays on screen.</param>
public readonly record struct TimelineFrame(int SourceIndex, TimeSpan Delay);

/// <summary>
/// Fits a source animation into the keyboard's frame limit without changing how long one loop takes:
/// too many frames are thinned out evenly over time, and frames longer than the keyboard can hold are
/// repeated while frames are left.
/// </summary>
public static class ScreenTimeline
{
    /// <summary>Shortest delay the keyboard knows: one delay unit.</summary>
    public static readonly TimeSpan ShortestDelay = ScreenAnimationEncoder.DelayUnit;

    /// <summary>Longest delay one frame can carry: 255 delay units.</summary>
    public static readonly TimeSpan LongestDelay = ScreenAnimationEncoder.DelayUnit * byte.MaxValue;

    /// <summary>Browsers play GIF delays under this as <see cref="BrowserFallbackDelay"/>; so do we.</summary>
    public static readonly TimeSpan BrowserMinimumDelay = TimeSpan.FromMilliseconds(20);

    /// <summary>The delay browsers use for GIF frames with a delay of 0 or 10 ms.</summary>
    public static readonly TimeSpan BrowserFallbackDelay = TimeSpan.FromMilliseconds(100);

    /// <summary>Plans the frames to send.</summary>
    /// <param name="sourceDelays">Delay of each source frame. One entry means a still picture.</param>
    /// <param name="maxFrames">How many frames the keyboard takes.</param>
    /// <returns>The frames in playing order. Several may show the same source frame.</returns>
    public static IReadOnlyList<TimelineFrame> Plan(IReadOnlyList<TimeSpan> sourceDelays, int maxFrames)
    {
        ArgumentNullException.ThrowIfNull(sourceDelays);
        ArgumentOutOfRangeException.ThrowIfZero(sourceDelays.Count, nameof(sourceDelays));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxFrames);
        if (sourceDelays.Count == 1)
        {
            return [new TimelineFrame(0, TimeSpan.Zero)];
        }

        var delays = sourceDelays.Select(NormalizeSourceDelay).ToArray();
        var kept = delays.Length <= maxFrames
            ? delays.Select((delay, index) => new TimelineFrame(index, delay)).ToList()
            : SampleEvenly(delays, maxFrames);
        return RepeatLongFrames(kept, maxFrames);
    }

    /// <summary>Applies the browser rule for very short GIF delays.</summary>
    /// <param name="delay">The delay stored in the file.</param>
    /// <returns>The delay to play.</returns>
    public static TimeSpan NormalizeSourceDelay(TimeSpan delay) => delay < BrowserMinimumDelay ? BrowserFallbackDelay : delay;

    private static List<TimelineFrame> SampleEvenly(TimeSpan[] delays, int maxFrames)
    {
        var starts = new long[delays.Length];
        long total = 0;
        for (var index = 0; index < delays.Length; index++)
        {
            starts[index] = total;
            total += delays[index].Ticks;
        }

        var chosen = new List<int>(maxFrames);
        for (var slot = 0; slot < maxFrames; slot++)
        {
            var frameAtTime = FrameShownAt(starts, total * slot / maxFrames);
            if (chosen.Count == 0 || chosen[^1] != frameAtTime)
            {
                chosen.Add(frameAtTime);
            }
        }

        return chosen
            .Select((sourceIndex, position) =>
            {
                var end = position + 1 < chosen.Count ? starts[chosen[position + 1]] : total;
                return new TimelineFrame(sourceIndex, TimeSpan.FromTicks(end - starts[sourceIndex]));
            })
            .ToList();
    }

    private static int FrameShownAt(long[] starts, long time)
    {
        var found = Array.BinarySearch(starts, time);
        return found >= 0 ? found : ~found - 1;
    }

    private static List<TimelineFrame> RepeatLongFrames(List<TimelineFrame> frames, int maxFrames)
    {
        var spareFrames = maxFrames - frames.Count;
        var result = new List<TimelineFrame>(maxFrames);
        foreach (var frame in frames)
        {
            var wantedCopies = (int)Math.Ceiling(frame.Delay / LongestDelay);
            var copies = 1 + Math.Min(Math.Max(wantedCopies - 1, 0), spareFrames);
            spareFrames -= copies - 1;
            result.AddRange(Enumerable.Repeat(frame with { Delay = frame.Delay / copies }, copies));
        }

        return result;
    }
}
