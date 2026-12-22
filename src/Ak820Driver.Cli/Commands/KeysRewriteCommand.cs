using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>ak820 keys rewrite</c>: takes a full backup, reads the key table, writes the very same
/// bytes back and compares what the keyboard then reports. The first test of <c>SET_KEY</c>; nothing
/// should change. The Fn layer and macros are not touched.
/// </summary>
internal sealed class KeysRewriteCommand(ControlCollectionLocator locator, BackupStore store)
{
    public async Task<int> ExecuteAsync(ConnectionTarget target, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        if (locator.Find(target)?.ControlCollection is not { } controlCollection)
        {
            output.WriteLine($"No AK820 found on the {target.ToString().ToLowerInvariant()} connection. Run 'ak820 list' to see what is attached.");
            return 1;
        }

        try
        {
            using var transport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.KeyTableWrite), packetLog);
            var client = new CommandClient(transport);
            var queries = new KeyboardQueries(client);

            var source = new BackupSource(target.ToString(), controlCollection.VendorId, controlCollection.ProductId);
            var backup = await new KeyboardBackupReader(queries, ResponsePolicy.Default).ReadAsync(source, cancellationToken);
            output.WriteLine($"Current state saved to {store.Save(backup)}");

            var writer = new KeyTableWriter(client, queries);
            var current = await writer.ReadAsync(cancellationToken);
            output.WriteLine($"Read the key table: {current.Length} bytes. Writing the same bytes back…");
            var readBack = await writer.WriteAndReadBackAsync(current, current, cancellationToken);

            var differences = Enumerable.Range(0, current.Length).Where(index => current[index] != readBack[index]).ToArray();
            output.WriteLine(differences.Length == 0
                ? "Verified: the keyboard reports exactly the table it had before."
                : $"Mismatch in {differences.Length} byte(s), first at offset {differences[0]}. Restore from the backup above.");
            return differences.Length == 0 ? 0 : 1;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException or InvalidOperationException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }
}
