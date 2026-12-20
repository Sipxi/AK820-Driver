using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Commands;

/// <summary>
/// Builds <c>SET_MUSIC_DATA_24G_64_BYTE</c> (0x3C), the per-key frame the official driver streams over
/// a 64-byte 2.4G dongle when <c>lightingVersion</c> is 1 (docs/RESEARCH_NOTES.md §7.4). The payload is
/// one RGB565 big-endian color per lit LED, in key-list order, with the level in header byte 5.
/// </summary>
public static class MusicFrame24GCommand
{
    /// <summary>The transfer for one frame.</summary>
    /// <param name="colorsInLedOrder">One color per lit LED, in the board's key-list order.</param>
    /// <param name="level">Music level (the driver sends 0 when the board has no <c>ledConfig</c>).</param>
    /// <returns>The transfer request; it splits into 56-byte chunks on a 64-byte report.</returns>
    public static TransferRequest Request(IReadOnlyList<RgbColor> colorsInLedOrder, byte level = 0)
    {
        ArgumentNullException.ThrowIfNull(colorsInLedOrder);
        ArgumentOutOfRangeException.ThrowIfZero(colorsInLedOrder.Count);

        var payload = new byte[colorsInLedOrder.Count * Rgb565.BytesPerColor];
        for (var ledPosition = 0; ledPosition < colorsInLedOrder.Count; ledPosition++)
        {
            Rgb565.WriteBigEndian(colorsInLedOrder[ledPosition], payload.AsSpan(ledPosition * Rgb565.BytesPerColor));
        }

        return new TransferRequest(Opcode.SetMusicData24G64Byte, payload.Length)
        {
            Payload = payload,
            HeaderParameter = level,
        };
    }
}
