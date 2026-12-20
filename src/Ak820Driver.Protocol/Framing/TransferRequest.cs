namespace Ak820Driver.Protocol.Framing;

/// <summary>
/// One logical command transfer, before it is split into report-sized frames.
/// </summary>
/// <param name="Opcode">The command opcode.</param>
/// <param name="ContentSize">Total number of content bytes the transfer covers.</param>
public sealed record TransferRequest(Opcode Opcode, int ContentSize)
{
    /// <summary>Address of the first chunk; each next chunk adds the chunk capacity.</summary>
    public int AddressStart { get; init; }

    /// <summary>Bytes to send. Shorter than <see cref="ContentSize"/> for read requests (usually empty).</summary>
    public ReadOnlyMemory<byte> Payload { get; init; }

    /// <summary>
    /// Byte 5 of every frame, the driver's one-byte <c>otherHeader</c> (the music level for streams).
    /// Zero when not set.
    /// </summary>
    public byte HeaderParameter { get; init; }

    /// <summary>Whether byte 6 of the final frame is set to 1, as the official driver does by default.</summary>
    public bool MarksLastPacket { get; init; } = true;
}
