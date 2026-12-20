using Ak820Driver.Device.Commands;
using Ak820Driver.Protocol;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Backup;

/// <summary>Reads the full keyboard state with GET commands only.</summary>
public sealed class KeyboardBackupReader(KeyboardQueries queries, ResponsePolicy responsePolicy)
{
    private const int MaxMacroActions = 256;
    private const int MaxStorageAddress = ushort.MaxValue;

    /// <summary>Reads every region into a backup.</summary>
    /// <param name="source">The device being read.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The backup.</returns>
    public async Task<KeyboardBackup> ReadAsync(BackupSource source, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        var regions = new List<BackupRegion>();
        var warnings = new List<string>();

        var deviceInfo = await queries.GetDeviceInfoAsync(responsePolicy, cancellationToken).ConfigureAwait(false);
        await ReadIntoAsync(KeyboardMemoryRegions.GameMode, regions, cancellationToken).ConfigureAwait(false);
        var ledEffect = await ReadIntoAsync(KeyboardMemoryRegions.LedEffect, regions, cancellationToken).ConfigureAwait(false);
        await ReadIntoAsync(KeyboardMemoryRegions.CustomLedData, regions, cancellationToken).ConfigureAwait(false);
        await ReadIntoAsync(KeyboardMemoryRegions.KeyMatrix, regions, cancellationToken).ConfigureAwait(false);
        await ReadIntoAsync(KeyboardMemoryRegions.FnKeyMatrix, regions, cancellationToken).ConfigureAwait(false);
        await TryReadIntoAsync(KeyboardMemoryRegions.DefaultFnKeyMatrix, regions, warnings, cancellationToken).ConfigureAwait(false);
        var macroIndex = await ReadIntoAsync(KeyboardMemoryRegions.MacroIndex, regions, cancellationToken).ConfigureAwait(false);
        await ReadMacroBlocksAsync(macroIndex, regions, warnings, cancellationToken).ConfigureAwait(false);

        return new KeyboardBackup(
            DateTimeOffset.Now,
            source.Connection,
            source.UsbVendorId,
            source.UsbProductId,
            deviceInfo.Info.FirmwareVersion,
            LedEffectCodec.Decode(ledEffect),
            regions,
            warnings);
    }

    private async Task<byte[]> ReadIntoAsync(MemoryRegion region, List<BackupRegion> regions, CancellationToken cancellationToken)
    {
        var data = await queries.ReadRegionAsync(region, responsePolicy, cancellationToken).ConfigureAwait(false);
        regions.Add(new BackupRegion(region.Name, (byte)region.Opcode, region.Address, Convert.ToHexString(data)));
        return data;
    }

    private async Task TryReadIntoAsync(
        MemoryRegion region, List<BackupRegion> regions, List<string> warnings, CancellationToken cancellationToken)
    {
        try
        {
            await ReadIntoAsync(region, regions, cancellationToken).ConfigureAwait(false);
        }
        catch (DeviceTimeoutException exception)
        {
            warnings.Add($"{region.Name} not read: {exception.Message}");
        }
    }

    private async Task ReadMacroBlocksAsync(
        byte[] macroIndex, List<BackupRegion> regions, List<string> warnings, CancellationToken cancellationToken)
    {
        foreach (var slot in MacroStorage.ParseIndex(macroIndex))
        {
            if (slot.BlockOffset + MacroStorage.HeaderLength > MaxStorageAddress)
            {
                warnings.Add($"macro {slot.SlotId} skipped: offset {slot.BlockOffset} is outside macro storage");
                continue;
            }

            var blockOffset = (int)slot.BlockOffset;
            var headerRegion = new MemoryRegion($"macro-{slot.SlotId}-header", Opcode.GetMacro, MacroStorage.HeaderLength, blockOffset);
            var header = await ReadIntoAsync(headerRegion, regions, cancellationToken).ConfigureAwait(false);
            var actionCount = MacroStorage.ReadActionCount(header);

            if (actionCount > MaxMacroActions)
            {
                warnings.Add($"macro {slot.SlotId} actions skipped: implausible count {actionCount}");
                continue;
            }

            if (actionCount > 0)
            {
                var actionsRegion = new MemoryRegion(
                    $"macro-{slot.SlotId}-actions",
                    Opcode.GetMacro,
                    actionCount * MacroStorage.ActionLength,
                    blockOffset + MacroStorage.HeaderLength);
                await ReadIntoAsync(actionsRegion, regions, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
