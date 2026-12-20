namespace Ak820Driver.Protocol.Commands;

/// <summary>Decoded <c>GET_DEVICE_INFO</c> payload (docs/RESEARCH_NOTES.md §5).</summary>
/// <param name="RomSize">Byte 0.</param>
/// <param name="IsMacroSpaceSizeReported">Byte 1 == 1: <paramref name="MacroSpaceSize"/> is valid.</param>
/// <param name="MacroSpaceSize">Bytes 2–3. The driver assumes 512 when not reported.</param>
/// <param name="VendorId">Bytes 4–5.</param>
/// <param name="ProductId">Bytes 6–7.</param>
/// <param name="FirmwareVersionRaw">Bytes 8–9, e.g. 0x0107 for firmware 1.07.</param>
/// <param name="Sensor">Bytes 10–11. Used by the driver to tell mice and hubs apart.</param>
/// <param name="Manufacturer">Bytes 12–13. Picks the dongle's keyboard config.</param>
/// <param name="Product">Bytes 14–15. Picks the dongle's keyboard config.</param>
/// <param name="WorkMode">Byte 16, connection mode.</param>
/// <param name="BatteryLevel">Byte 17.</param>
/// <param name="ChargeStatus">Byte 18.</param>
/// <param name="CurrentProfile">Byte 19.</param>
/// <param name="AxisInfo">Bytes 20–21 (Hall-effect boards).</param>
/// <param name="TftMaxFrames">Bytes 22–23.</param>
/// <param name="GifMaxFrames">Bytes 24–25.</param>
/// <param name="LedMaxFrames">Bytes 26–27.</param>
/// <param name="TftDirection">Byte 28; 0xFF means no screen.</param>
/// <param name="RtPrecision">Byte 29 (Hall-effect boards).</param>
/// <param name="FrameVersion">Byte 30. Version 1 makes the driver use 2 s timeouts.</param>
/// <param name="LightingVersion">Byte 31. Version 1 enables the 2.4G RGB565 music stream.</param>
/// <param name="FirmwareStatus">Byte 32.</param>
/// <param name="MaxProfile">Byte 33.</param>
/// <param name="TftColorByteOrder">Byte 35.</param>
/// <param name="ExternalVersionRaw">Bytes 36–37, or <c>null</c> when the device reports 0xFFFF.</param>
/// <param name="MaterialCount">Byte 38.</param>
public sealed record DeviceInfo(
    byte RomSize,
    bool IsMacroSpaceSizeReported,
    ushort MacroSpaceSize,
    ushort VendorId,
    ushort ProductId,
    ushort FirmwareVersionRaw,
    ushort Sensor,
    ushort Manufacturer,
    ushort Product,
    byte WorkMode,
    byte BatteryLevel,
    byte ChargeStatus,
    byte CurrentProfile,
    ushort AxisInfo,
    ushort TftMaxFrames,
    ushort GifMaxFrames,
    ushort LedMaxFrames,
    byte TftDirection,
    byte RtPrecision,
    byte FrameVersion,
    byte LightingVersion,
    byte FirmwareStatus,
    byte MaxProfile,
    byte TftColorByteOrder,
    ushort? ExternalVersionRaw,
    byte MaterialCount)
{
    /// <summary>Firmware version as the official driver shows it, e.g. "1.07".</summary>
    public string FirmwareVersion => VersionFormatter.Format(FirmwareVersionRaw);

    /// <summary>External version as the official driver shows it, or <c>null</c> when absent.</summary>
    public string? ExternalVersion => ExternalVersionRaw is { } raw ? VersionFormatter.Format(raw) : null;
}
