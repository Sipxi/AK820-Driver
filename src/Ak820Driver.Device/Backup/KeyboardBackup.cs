using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Backup;

/// <summary>Snapshot of everything the keyboard stores, taken before any write.</summary>
/// <param name="CreatedAt">When the snapshot was taken.</param>
/// <param name="Connection">How the keyboard was connected, e.g. "Wired".</param>
/// <param name="UsbVendorId">USB vendor ID of the device that answered.</param>
/// <param name="UsbProductId">USB product ID of the device that answered.</param>
/// <param name="FirmwareVersion">Firmware version from device info.</param>
/// <param name="LedEffect">The active lighting effect, decoded for readability.</param>
/// <param name="Regions">Raw bytes of every region read, enough to restore it.</param>
/// <param name="Warnings">Optional regions that could not be read.</param>
public sealed record KeyboardBackup(
    DateTimeOffset CreatedAt,
    string Connection,
    ushort UsbVendorId,
    ushort UsbProductId,
    string FirmwareVersion,
    LedEffect LedEffect,
    IReadOnlyList<BackupRegion> Regions,
    IReadOnlyList<string> Warnings);
