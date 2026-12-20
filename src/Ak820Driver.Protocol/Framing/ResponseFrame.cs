using System.Diagnostics.CodeAnalysis;

namespace Ak820Driver.Protocol.Framing;

/// <summary>A decoded 0x55 response frame (docs/RESEARCH_NOTES.md §3).</summary>
/// <param name="Opcode">Opcode the response belongs to.</param>
/// <param name="LengthOrType">Byte 2: payload length or a command-specific type.</param>
/// <param name="Address">Little-endian address from bytes 3–4.</param>
/// <param name="Payload">Bytes from offset 8 to the end of the report.</param>
public sealed record ResponseFrame(byte Opcode, byte LengthOrType, int Address, ReadOnlyMemory<byte> Payload)
{
    /// <summary>Parses an input report payload (without the report ID byte).</summary>
    /// <param name="report">The input report payload.</param>
    /// <param name="frame">The parsed frame, when this returns <c>true</c>.</param>
    /// <returns><c>false</c> if the report is too short or is not a 0x55 response.</returns>
    public static bool TryParse(ReadOnlySpan<byte> report, [NotNullWhen(true)] out ResponseFrame? frame)
    {
        if (report.Length < FrameLayout.HeaderLength || report[FrameLayout.MagicOffset] != FrameLayout.ResponseMagic)
        {
            frame = null;
            return false;
        }

        frame = new ResponseFrame(
            Opcode: report[FrameLayout.OpcodeOffset],
            LengthOrType: report[FrameLayout.LengthOffset],
            Address: report[FrameLayout.AddressLowOffset] | report[FrameLayout.AddressHighOffset] << 8,
            Payload: report[FrameLayout.HeaderLength..].ToArray());
        return true;
    }
}
