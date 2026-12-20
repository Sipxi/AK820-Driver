using System.Buffers.Binary;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Commands;

/// <summary>Request and decoder for <c>GET_DEVICE_INFO</c> (0x10), docs/RESEARCH_NOTES.md §5.</summary>
public static class GetDeviceInfoCommand
{
    /// <summary>Number of payload bytes the device returns.</summary>
    public const int PayloadLength = 48;

    private const ushort NoExternalVersion = 0xFFFF;

    /// <summary>The request: no payload, content size 48, last-packet flag set.</summary>
    public static TransferRequest Request { get; } = new(Opcode.GetDeviceInfo, PayloadLength);

    /// <summary>Decodes the response payload.</summary>
    /// <param name="payload">At least <see cref="PayloadLength"/> bytes taken from response offset 8.</param>
    /// <returns>The decoded device info.</returns>
    /// <exception cref="ArgumentException">The payload is too short.</exception>
    public static DeviceInfo Decode(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < PayloadLength)
        {
            throw new ArgumentException($"Device info needs {PayloadLength} bytes, got {payload.Length}.", nameof(payload));
        }

        var externalVersion = ReadUInt16(payload, 36);
        return new DeviceInfo(
            RomSize: payload[0],
            IsMacroSpaceSizeReported: payload[1] == 1,
            MacroSpaceSize: ReadUInt16(payload, 2),
            VendorId: ReadUInt16(payload, 4),
            ProductId: ReadUInt16(payload, 6),
            FirmwareVersionRaw: ReadUInt16(payload, 8),
            Sensor: ReadUInt16(payload, 10),
            Manufacturer: ReadUInt16(payload, 12),
            Product: ReadUInt16(payload, 14),
            WorkMode: payload[16],
            BatteryLevel: payload[17],
            ChargeStatus: payload[18],
            CurrentProfile: payload[19],
            AxisInfo: ReadUInt16(payload, 20),
            TftMaxFrames: ReadUInt16(payload, 22),
            GifMaxFrames: ReadUInt16(payload, 24),
            LedMaxFrames: ReadUInt16(payload, 26),
            TftDirection: payload[28],
            RtPrecision: payload[29],
            FrameVersion: payload[30],
            LightingVersion: payload[31],
            FirmwareStatus: payload[32],
            MaxProfile: payload[33],
            TftColorByteOrder: payload[35],
            ExternalVersionRaw: externalVersion == NoExternalVersion ? null : externalVersion,
            MaterialCount: payload[38]);
    }

    private static ushort ReadUInt16(ReadOnlySpan<byte> payload, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(payload[offset..]);
}
