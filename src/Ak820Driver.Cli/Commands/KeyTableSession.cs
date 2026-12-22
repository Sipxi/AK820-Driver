using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Keys;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Shared steps of the key table commands: open with the key-table allowlist, take a full backup, read the
/// table, write a new one and compare what the keyboard then reports.
/// </summary>
internal static class KeyTableSession
{
    /// <summary>
    /// Backs up, lets <c>deriveNewTable</c> build the new table from the current one (printing what it
    /// changes), writes it and verifies it.
    /// </summary>
    public static async Task<int> RunAsync(
        ControlCollectionLocator locator,
        BackupStore store,
        ConnectionTarget target,
        KeyLayer layer,
        Func<byte[], byte[]> deriveNewTable,
        IPacketLog packetLog,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        if (locator.Find(target)?.ControlCollection is not { } controlCollection)
        {
            output.WriteLine($"No AK820 found on the {target.ToString().ToLowerInvariant()} connection. Run 'ak820 list' to see what is attached.");
            return 1;
        }

        try
        {
            using var transport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(layer == KeyLayer.Fn ? OpcodeAllowlists.FnLayerWrite : OpcodeAllowlists.KeyTableWrite), packetLog);
            var client = new CommandClient(transport);
            var queries = new KeyboardQueries(client);

            var source = new BackupSource(target.ToString(), controlCollection.VendorId, controlCollection.ProductId);
            var backup = await new KeyboardBackupReader(queries, ResponsePolicy.Default).ReadAsync(source, cancellationToken);
            output.WriteLine($"Current state saved to {store.Save(backup)}");

            var writer = new KeyTableWriter(client, queries, layer);
            var current = await writer.ReadAsync(cancellationToken);
            var wanted = deriveNewTable(current);
            var readBack = await writer.WriteAndReadBackAsync(current, wanted, cancellationToken);

            var differences = Enumerable.Range(0, wanted.Length).Where(index => wanted[index] != readBack[index]).ToArray();
            output.WriteLine(differences.Length == 0
                ? "Verified: the keyboard reports exactly the table that was written."
                : $"Mismatch in {differences.Length} byte(s), first at offset {differences[0]}. Restore from the backup above.");
            return differences.Length == 0 ? 0 : 1;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException or InvalidOperationException or ArgumentException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }
}
