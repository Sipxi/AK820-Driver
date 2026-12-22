using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Macros;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Shared steps of the macro write commands: open with the macro allowlist, take a full backup, read the
/// macros, write the new set and compare what the keyboard then reports.
/// </summary>
internal static class MacroSession
{
    /// <summary>Backs up, lets <c>deriveMacros</c> build the new set from the current one, writes it and verifies it.</summary>
    public static async Task<int> RunAsync(
        ControlCollectionLocator locator,
        BackupStore store,
        ConnectionTarget target,
        Func<IReadOnlyList<Macro>, IReadOnlyList<Macro>> deriveMacros,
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
            using var transport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.MacroWrite), packetLog);
            var client = new CommandClient(transport);
            var queries = new KeyboardQueries(client);

            var source = new BackupSource(target.ToString(), controlCollection.VendorId, controlCollection.ProductId);
            var backup = await new KeyboardBackupReader(queries, ResponsePolicy.Default).ReadAsync(source, cancellationToken);
            output.WriteLine($"Current state saved to {store.Save(backup)}");

            var wanted = deriveMacros(await new MacroReader(queries).ReadAsync(cancellationToken));
            var readBack = await new MacroWriter(client, queries).WriteAndReadBackAsync(wanted, cancellationToken);

            var before = MacroStorageCodec.Encode(wanted);
            var after = MacroStorageCodec.Encode(readBack);
            var same = before.Index.AsSpan().SequenceEqual(after.Index) && before.Blocks.AsSpan().SequenceEqual(after.Blocks);
            output.WriteLine(same
                ? $"Verified: the keyboard reports the {readBack.Count} macro(s) that were written."
                : "Mismatch: the macros read back differ. Restore from the backup above.");
            return same ? 0 : 1;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException or ArgumentException or InvalidOperationException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }
}
