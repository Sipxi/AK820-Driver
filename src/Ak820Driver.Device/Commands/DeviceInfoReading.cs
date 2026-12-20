using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Commands;

/// <summary>Decoded device info together with the raw bytes, kept for verification notes.</summary>
/// <param name="Info">The decoded fields.</param>
/// <param name="RawPayload">The 48 payload bytes as received.</param>
public sealed record DeviceInfoReading(DeviceInfo Info, IReadOnlyList<byte> RawPayload);
