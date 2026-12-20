namespace Ak820Driver.Device.Backup;

/// <summary>Identifies the device a backup is read from.</summary>
/// <param name="Connection">How the keyboard is connected, e.g. "Wired".</param>
/// <param name="UsbVendorId">USB vendor ID.</param>
/// <param name="UsbProductId">USB product ID.</param>
public sealed record BackupSource(string Connection, ushort UsbVendorId, ushort UsbProductId);
