using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Macros;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>ak820 macros rewrite</c>: takes a full backup, reads every macro, writes the same macros
/// back the way the driver does and compares the encoded storage before and after. The first test of
/// <c>SET_MACRO</c>; nothing should change. Keys and the Fn layer are not touched.
/// </summary>
internal sealed class MacrosRewriteCommand(ControlCollectionLocator locator, BackupStore store)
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
            using var transport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.MacroWrite), packetLog);
            var client = new CommandClient(transport);
            var queries = new KeyboardQueries(client);

            var source = new BackupSource(target.ToString(), controlCollection.VendorId, controlCollection.ProductId);
            var backup = await new KeyboardBackupReader(queries, ResponsePolicy.Default).ReadAsync(source, cancellationToken);
            output.WriteLine($"Current state saved to {store.Save(backup)}");

            var macros = await new MacroReader(queries).ReadAsync(cancellationToken);
            output.WriteLine($"Read {macros.Count} macro(s), {MacroStorageCodec.BlockBytes(macros)} bytes. Writing them back unchanged…");
            var readBack = await new MacroWriter(client, queries).WriteAndReadBackAsync(macros, cancellationToken);

            var before = MacroStorageCodec.Encode(macros);
            var after = MacroStorageCodec.Encode(readBack);
            var same = before.Index.AsSpan().SequenceEqual(after.Index) && before.Blocks.AsSpan().SequenceEqual(after.Blocks);
            output.WriteLine(same
                ? $"Verified: the keyboard reports the same {readBack.Count} macro(s)."
                : "Mismatch: the macros read back differ. Restore from the backup above.");
            return same ? 0 : 1;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException or ArgumentException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }
}
