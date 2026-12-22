using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Commands;

/// <summary>
/// Builds the per-key frame the official driver streams over the USB cable with <c>GET_LED_DATA</c>
/// (0x32), despite its name (docs/RESEARCH_NOTES.md §7.4 and §11): one <c>[led index, red, green, blue]</c>
/// per lit key, in key-list order, with the level in header byte 5. The keyboard answers every chunk.
/// </summary>
public static class LiveFrameUsbCommand
{
    private const int BytesPerKey = 4;

    /// <summary>The transfer for one frame.</summary>
    /// <param name="ledIndices">The LED index of every lit key, in key-list order.</param>
    /// <param name="colorsInLedOrder">One color per lit key, in the same order.</param>
    /// <param name="level">Music level; the driver sends 0 when the board has no <c>ledConfig</c>.</param>
    /// <returns>The transfer request; it splits into 56-byte chunks on a 64-byte report.</returns>
    public static TransferRequest Request(IReadOnlyList<int> ledIndices, IReadOnlyList<RgbColor> colorsInLedOrder, byte level = 0)
    {
        ArgumentNullException.ThrowIfNull(ledIndices);
        ArgumentNullException.ThrowIfNull(colorsInLedOrder);
        ArgumentOutOfRangeException.ThrowIfZero(colorsInLedOrder.Count);
        if (ledIndices.Count != colorsInLedOrder.Count)
        {
            throw new ArgumentException($"Got {colorsInLedOrder.Count} colors for {ledIndices.Count} keys.", nameof(colorsInLedOrder));
        }

        var payload = new byte[colorsInLedOrder.Count * BytesPerKey];
        for (var position = 0; position < colorsInLedOrder.Count; position++)
        {
            var offset = position * BytesPerKey;
            payload[offset] = checked((byte)ledIndices[position]);
            payload[offset + 1] = colorsInLedOrder[position].Red;
            payload[offset + 2] = colorsInLedOrder[position].Green;
            payload[offset + 3] = colorsInLedOrder[position].Blue;
        }

        return new TransferRequest(Opcode.GetLedData, payload.Length)
        {
            Payload = payload,
            HeaderParameter = level,
        };
    }
}
