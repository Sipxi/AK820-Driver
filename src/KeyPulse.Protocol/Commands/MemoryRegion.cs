using KeyPulse.Protocol.Framing;

namespace KeyPulse.Protocol.Commands;

/// <summary>A block of keyboard state that one GET command returns.</summary>
/// <param name="Name">Stable name used in backups.</param>
/// <param name="Opcode">The GET opcode.</param>
/// <param name="Length">Number of bytes to read.</param>
/// <param name="Address">Start address inside the command's storage.</param>
public sealed record MemoryRegion(string Name, Opcode Opcode, int Length, int Address = 0)
{
    /// <summary>The read request for this region.</summary>
    public TransferRequest ToRequest() => new(Opcode, Length) { AddressStart = Address };
}
