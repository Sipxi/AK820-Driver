using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Streaming;

namespace Ak820Driver.Cli.Commands;

/// <summary>Opens the live stream for a CLI command and prints why when it cannot.</summary>
internal static class LiveStreamOpener
{
    public static async Task<LiveStreamConnection?> OpenAsync(
        ControlCollectionLocator locator, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        var result = await LiveStreamConnection.TryOpenAsync(locator, packetLog, cancellationToken);
        if (result.Connection is null)
        {
            output.WriteLine($"{result.FailureReason} Run 'keypulse list' to see what is attached.");
        }

        return result.Connection;
    }
}
