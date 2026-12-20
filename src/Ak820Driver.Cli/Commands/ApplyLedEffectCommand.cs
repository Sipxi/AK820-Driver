using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Shared flow of <c>keypulse effect set</c> and <c>keypulse effect restore</c>: saves a fresh backup,
/// derives the wanted effect from the current one, writes it with SET_LED_EFFECT and reads it back.
/// </summary>
internal sealed class ApplyLedEffectCommand(ControlCollectionLocator locator, BackupStore store)
{
    public async Task<int> ExecuteAsync(
        Func<LedEffect, LedEffect> deriveWantedEffect,
        ConnectionTarget target,
        IPacketLog packetLog,
        TextWriter output,
        CancellationToken cancellationToken)
    {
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

            var wantedEffect = deriveWantedEffect(freshBackup.LedEffect);
            output.WriteLine($"Current: {LedEffectFormatter.Format(freshBackup.LedEffect)}");
            output.WriteLine($"Writing: {LedEffectFormatter.Format(wantedEffect)}");
            if (freshBackup.LedEffect.WithoutStorageMarkers() == wantedEffect.WithoutStorageMarkers())
            {
                output.WriteLine("Same as the current effect: the lighting should not change.");
            }

            var readBack = await new LedEffectWriter(client, queries).WriteAndReadBackAsync(wantedEffect, ResponsePolicy.Default, cancellationToken);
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
}
