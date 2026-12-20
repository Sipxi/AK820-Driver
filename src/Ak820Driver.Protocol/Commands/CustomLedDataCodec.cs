using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Commands;

/// <summary>
/// The per-key colors of lighting mode 128: 128 slots of <c>[led index, red, green, blue]</c>, slot N
/// holding LED index N (official driver <c>setCustomLEDData</c>, docs/driver-excerpts/README.md).
/// </summary>
public static class CustomLedDataCodec
{
    /// <summary>Number of LED slots.</summary>
    public const int SlotCount = 128;

    /// <summary>Payload length of GET_ and SET_CUSTOM_LED_DATA.</summary>
    public const int PayloadLength = SlotCount * BytesPerSlot;

    private const int BytesPerSlot = 4;

    /// <summary>Encodes colors indexed by LED index.</summary>
    /// <param name="colorsByLedIndex">Up to <see cref="SlotCount"/> colors; missing slots are black.</param>
    /// <returns>A new 512-byte payload.</returns>
    public static byte[] Encode(IReadOnlyList<RgbColor> colorsByLedIndex)
    {
        ArgumentNullException.ThrowIfNull(colorsByLedIndex);
        var payload = new byte[PayloadLength];
        for (var slot = 0; slot < SlotCount; slot++)
        {
            var color = slot < colorsByLedIndex.Count ? colorsByLedIndex[slot] : RgbColor.Black;
            var offset = slot * BytesPerSlot;
            payload[offset] = (byte)slot;
            payload[offset + 1] = color.Red;
            payload[offset + 2] = color.Green;
            payload[offset + 3] = color.Blue;
        }

        return payload;
    }

    /// <summary>Decodes colors indexed by LED index.</summary>
    /// <param name="payload">At least <see cref="PayloadLength"/> bytes.</param>
    /// <returns><see cref="SlotCount"/> colors.</returns>
    public static RgbColor[] Decode(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < PayloadLength)
        {
            throw new ArgumentException($"Custom LED data needs {PayloadLength} bytes, got {payload.Length}.", nameof(payload));
        }

        var colors = new RgbColor[SlotCount];
        for (var slot = 0; slot < SlotCount; slot++)
        {
            var offset = slot * BytesPerSlot;
            colors[slot] = new RgbColor(payload[offset + 1], payload[offset + 2], payload[offset + 3]);
        }

        return colors;
    }

    /// <summary>The <c>SET_CUSTOM_LED_DATA</c> (0x24) transfer for the colors.</summary>
    /// <param name="colorsByLedIndex">Colors indexed by LED index.</param>
    /// <returns>The write request (10 frames on a 64-byte report).</returns>
    public static TransferRequest WriteRequest(IReadOnlyList<RgbColor> colorsByLedIndex) =>
        new(Opcode.SetCustomLedData, PayloadLength) { Payload = Encode(colorsByLedIndex) };
}
