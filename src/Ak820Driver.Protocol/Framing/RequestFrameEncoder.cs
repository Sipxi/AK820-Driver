namespace Ak820Driver.Protocol.Framing;

/// <summary>
/// Splits a <see cref="TransferRequest"/> into AA frames the way the official web driver does
/// (docs/RESEARCH_NOTES.md §3, function <c>tj</c>/<c>nj</c> in docs/driver-excerpts/README.md).
/// </summary>
public static class RequestFrameEncoder
{
    private const int MaxChunkLength = byte.MaxValue;

    /// <summary>Encodes the request into one frame per chunk.</summary>
    /// <param name="request">The transfer to encode.</param>
    /// <param name="reportLength">Output report length without the report ID byte (64 on the AK820).</param>
    /// <returns>Frames of exactly <paramref name="reportLength"/> bytes, in sending order.</returns>
    public static IReadOnlyList<byte[]> Encode(TransferRequest request, int reportLength)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(request.ContentSize, 0);

        var chunkCapacity = reportLength - FrameLayout.HeaderLength;
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(chunkCapacity, 0, nameof(reportLength));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(chunkCapacity, MaxChunkLength, nameof(reportLength));

        var chunkCount = (request.ContentSize + chunkCapacity - 1) / chunkCapacity;
        return Enumerable.Range(0, chunkCount)
            .Select(chunkIndex => EncodeChunk(request, chunkIndex, chunkCount, chunkCapacity, reportLength))
            .ToList();
    }

    private static byte[] EncodeChunk(TransferRequest request, int chunkIndex, int chunkCount, int chunkCapacity, int reportLength)
    {
        var contentOffset = chunkIndex * chunkCapacity;
        var isLastChunk = chunkIndex == chunkCount - 1;
        var chunkLength = isLastChunk ? request.ContentSize - contentOffset : chunkCapacity;
        var address = request.AddressStart + contentOffset;

        var frame = new byte[reportLength];
        frame[FrameLayout.MagicOffset] = FrameLayout.RequestMagic;
        frame[FrameLayout.OpcodeOffset] = (byte)request.Opcode;
        frame[FrameLayout.LengthOffset] = (byte)chunkLength;
        frame[FrameLayout.AddressLowOffset] = (byte)address;
        frame[FrameLayout.AddressHighOffset] = (byte)(address >> 8);
        frame[FrameLayout.HeaderParameterOffset] = request.HeaderParameter;
        frame[FrameLayout.LastPacketFlagOffset] = request.MarksLastPacket && isLastChunk ? (byte)1 : (byte)0;
        CopyPayloadSlice(request.Payload.Span, contentOffset, chunkCapacity, frame);
        return frame;
    }

    private static void CopyPayloadSlice(ReadOnlySpan<byte> payload, int contentOffset, int chunkCapacity, byte[] frame)
    {
        if (contentOffset >= payload.Length)
        {
            return;
        }

        var sliceLength = Math.Min(chunkCapacity, payload.Length - contentOffset);
        payload.Slice(contentOffset, sliceLength).CopyTo(frame.AsSpan(FrameLayout.HeaderLength));
    }
}
