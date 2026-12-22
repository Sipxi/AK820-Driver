using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Protocol.Keys;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>ak820 keys rewrite [--fn]</c>: takes a full backup, reads the key table, writes the very same
/// bytes back and compares what the keyboard then reports. With <c>--fn</c> the same for the Fn layer.
/// </summary>
internal sealed class KeysRewriteCommand(ControlCollectionLocator locator, BackupStore store)
{
    public Task<int> ExecuteAsync(ConnectionTarget target, KeyLayer layer, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken) =>
        KeyTableSession.RunAsync(locator, store, target, layer, current =>
        {
            output.WriteLine($"Read the {(layer == KeyLayer.Fn ? "Fn layer" : "key table")}: {current.Length} bytes. Writing the same bytes back…");
            return current;
        }, packetLog, output, cancellationToken);
}
