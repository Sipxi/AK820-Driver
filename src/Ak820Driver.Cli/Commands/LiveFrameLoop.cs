using System.Diagnostics;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Commands;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Cli.Commands;

/// <summary>Streams frames on the 2.4G stream at a fixed interval; the keyboard shows them only while they keep coming.</summary>
internal static class LiveFrameLoop
{
    /// <summary>The official driver's music frame interval (50 ms timer, latest frame wins).</summary>
    public static readonly TimeSpan DriverFrameInterval = TimeSpan.FromMilliseconds(50);

    /// <summary>Sends the same frame every <see cref="DriverFrameInterval"/> for the given duration.</summary>
    public static Task<LiveFrameStatistics> HoldAsync(
        CommandClient client, IReadOnlyList<RgbColor> colorsInLedOrder, TimeSpan duration, CancellationToken cancellationToken) =>
        RunAsync(client, _ => colorsInLedOrder, DriverFrameInterval, duration, cancellationToken);

    /// <summary>Renders and sends one frame per interval until the duration is over.</summary>
    /// <param name="client">The open stream connection.</param>
    /// <param name="renderFrame">Colors in LED order for the time since the start.</param>
    /// <param name="frameInterval">Time between frames.</param>
    /// <param name="duration">How long to stream.</param>
    /// <param name="cancellationToken">Stops the stream.</param>
    /// <returns>Frame count and how long sending took.</returns>
    public static async Task<LiveFrameStatistics> RunAsync(
        CommandClient client,
        Func<TimeSpan, IReadOnlyList<RgbColor>> renderFrame,
        TimeSpan frameInterval,
        TimeSpan duration,
        CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(frameInterval);
        var sinceStart = Stopwatch.StartNew();
        var sendTime = new Stopwatch();
        var framesSent = 0;
        var slowestSend = TimeSpan.Zero;

        while (sinceStart.Elapsed < duration)
        {
            var request = MusicFrame24GCommand.Request(renderFrame(sinceStart.Elapsed));
            sendTime.Restart();
            await client.SendWithoutWaitingAsync(request, cancellationToken);
            slowestSend = TimeSpan.FromTicks(Math.Max(slowestSend.Ticks, sendTime.Elapsed.Ticks));
            framesSent++;
            await timer.WaitForNextTickAsync(cancellationToken);
        }

        return new LiveFrameStatistics(framesSent, sinceStart.Elapsed, slowestSend);
    }
}

/// <summary>What a streaming run achieved.</summary>
/// <param name="FramesSent">Frames written.</param>
/// <param name="Elapsed">Wall time of the run.</param>
/// <param name="SlowestSend">Longest time one frame took to write.</param>
internal sealed record LiveFrameStatistics(int FramesSent, TimeSpan Elapsed, TimeSpan SlowestSend)
{
    public double FramesPerSecond => FramesSent / Elapsed.TotalSeconds;

    public override string ToString() =>
        $"{FramesSent} frames in {Elapsed.TotalSeconds:F1} s = {FramesPerSecond:F1} FPS, slowest frame write {SlowestSend.TotalMilliseconds:F1} ms";
}
