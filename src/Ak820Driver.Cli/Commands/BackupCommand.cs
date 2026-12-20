using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Cli.Commands;

/// <summary>Implements <c>keypulse backup</c>: reads all stored settings with GET commands and saves them as JSON.</summary>
internal sealed class BackupCommand(ControlCollectionLocator locator, BackupStore store)
{
    public async Task<int> ExecuteAsync(ConnectionTarget target, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        var detection = locator.Find(target);
        if (detection?.ControlCollection is not { } controlCollection)
        {
            output.WriteLine($"No AK820 found on the {target.ToString().ToLowerInvariant()} connection. Run 'keypulse list' to see what is attached.");
            return 1;
        }

        output.WriteLine($"Reading keyboard state from {controlCollection.VendorId:X4}:{controlCollection.ProductId:X4} ({detection.Profile})...");
        try
        {
            using var transport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.BackupQueries), packetLog);
            var reader = new KeyboardBackupReader(new KeyboardQueries(new CommandClient(transport)), ResponsePolicy.Default);
            var source = new BackupSource(target.ToString(), controlCollection.VendorId, controlCollection.ProductId);
            var backup = await reader.ReadAsync(source, cancellationToken);
            var path = store.Save(backup);

            output.WriteLine($"Saved {backup.Regions.Count} regions to {path}");
            output.WriteLine($"Firmware {backup.FirmwareVersion}, LED effect mode 0x{backup.LedEffect.Mode:X2}, brightness {backup.LedEffect.Brightness}, speed {backup.LedEffect.Speed}");
            foreach (var warning in backup.Warnings)
            {
                output.WriteLine($"Warning: {warning}");
            }

            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }
}
