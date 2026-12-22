using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>ak820 keys rewrite</c>: takes a full backup, reads the key table, writes the very same
/// bytes back and compares what the keyboard then reports. Nothing should change; Fn layer untouched.
/// </summary>
internal sealed class KeysRewriteCommand(ControlCollectionLocator locator, BackupStore store)
{
    public Task<int> ExecuteAsync(ConnectionTarget target, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken) =>
        KeyTableSession.RunAsync(locator, store, target, current =>
        {
            output.WriteLine($"Read the key table: {current.Length} bytes. Writing the same bytes back…");
            return current;
        }, packetLog, output, cancellationToken);
}
