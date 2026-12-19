using System.Diagnostics.CodeAnalysis;
using KeyPulse.Device.Backup;
using KeyPulse.Device.Commands;
using KeyPulse.Device.Logging;
using KeyPulse.Device.Transport;
using KeyPulse.Protocol.Commands;
using KeyPulse.Protocol.Safety;

namespace KeyPulse.Cli.Commands;

/// <summary>
/// Implements <c>keypulse effect restore</c>: saves a fresh backup, writes the LED effect from an older
/// backup with SET_LED_EFFECT and reads it back to confirm what the keyboard stored.
/// </summary>
internal sealed class RestoreLedEffectCommand(ControlCollectionLocator locator, BackupStore store)
{
    public async Task<int> ExecuteAsync(
        string backupPath, ConnectionTarget target, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        if (!TryLoadEffect(backupPath, output, out var wantedEffect))
        {
            return 1;
        }

        var detection = locator.Find(target);
        if (detection?.ControlCollection is not { } controlCollection)
        {
            output.WriteLine($"No AK820 found on the {target.ToString().ToLowerInvariant()} connection. Run 'keypulse list' to see what is attached.");
            return 1;
        }

        try
        {
            using var transport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.LedEffectWrite), packetLog);
            var client = new CommandClient(transport);
            var queries = new KeyboardQueries(client);

            var source = new BackupSource(target.ToString(), controlCollection.VendorId, controlCollection.ProductId);
            var freshBackup = await new KeyboardBackupReader(queries, ResponsePolicy.Default).ReadAsync(source, cancellationToken);
            output.WriteLine($"Current state saved to {store.Save(freshBackup)}");

            output.WriteLine($"Current: {LedEffectFormatter.Format(freshBackup.LedEffect)}");
            output.WriteLine($"Writing: {LedEffectFormatter.Format(wantedEffect)}");
            if (freshBackup.LedEffect.WithoutStorageMarkers() == wantedEffect.WithoutStorageMarkers())
            {
                output.WriteLine("Same as the current effect: the lighting should not change.");
            }

            var writer = new LedEffectWriter(client, queries);
            var readBack = await writer.WriteAndReadBackAsync(wantedEffect, ResponsePolicy.Default, cancellationToken);
            output.WriteLine($"Read back: {LedEffectFormatter.Format(readBack)}");

            var stored = readBack.WithoutStorageMarkers() == wantedEffect.WithoutStorageMarkers();
            output.WriteLine(stored ? "Verified: the keyboard stored the effect." : "Mismatch: the keyboard stored something else.");
            return stored ? 0 : 1;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }

    private static bool TryLoadEffect(string backupPath, TextWriter output, [NotNullWhen(true)] out LedEffect? effect)
    {
        effect = null;
        if (!File.Exists(backupPath))
        {
            output.WriteLine($"Backup not found: {backupPath}");
            return false;
        }

        var region = BackupStore.Load(backupPath).Regions
            .FirstOrDefault(candidate => candidate.Name == KeyboardMemoryRegions.LedEffect.Name);
        if (region is null)
        {
            output.WriteLine($"The backup has no {KeyboardMemoryRegions.LedEffect.Name} region: {backupPath}");
            return false;
        }

        effect = LedEffectCodec.Decode(Convert.FromHexString(region.DataHex));
        return true;
    }
}
