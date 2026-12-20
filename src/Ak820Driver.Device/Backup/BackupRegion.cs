namespace Ak820Driver.Device.Backup;

/// <summary>Raw bytes of one region as read from the device.</summary>
/// <param name="Name">Region name, e.g. "key-matrix" or "macro-3-actions".</param>
/// <param name="Opcode">GET opcode used to read it.</param>
/// <param name="Address">Start address of the read.</param>
/// <param name="DataHex">The bytes as an uppercase hex string.</param>
public sealed record BackupRegion(string Name, byte Opcode, int Address, string DataHex);
