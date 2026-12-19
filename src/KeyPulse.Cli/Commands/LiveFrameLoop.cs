using KeyPulse.Core.Lighting;
using KeyPulse.Device.Commands;
using KeyPulse.Protocol.Commands;

namespace KeyPulse.Cli.Commands;

/// <summary>Repeats a frame on the 2.4G stream; the keyboard shows it only while frames keep coming.</summary>
internal static class LiveFrameLoop
{
    /// <summary>The official driver's music frame interval (50 ms timer, latest frame wins).</summary>
    public static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(50);

    /// <summary>Sends the frame every <see cref="FrameInterval"/> for the given duration.</summary>
    /// <returns>Number of frames sent.</returns>
    public static async Task<int> HoldAsync(
        CommandClient client, IReadOnlyList<RgbColor> colorsInLedOrder, TimeSpan duration, CancellationToken cancellationToken)
    {
        var request = MusicFrame24GCommand.Request(colorsInLedOrder);
        using var timer = new PeriodicTimer(FrameInterval);
        var framesSent = 0;
        for (var remaining = duration; remaining > TimeSpan.Zero; remaining -= FrameInterval)
        {
            await client.SendWithoutWaitingAsync(request, cancellationToken);
            framesSent++;
            await timer.WaitForNextTickAsync(cancellationToken);
        }

        return framesSent;
    }
}
