namespace Ak820Driver.Protocol.Safety;

/// <summary>
/// Last line of defence before bytes reach the keyboard. The transport must run every outgoing
/// report payload (without the report ID byte) through <see cref="EnsureAllowed"/>, whatever
/// encoder or header layout produced it. A report passes only if it is a request frame
/// (byte 0 = <see cref="RequestMagic"/>), its opcode (byte 1) is not forbidden, and the opcode is in the
/// allowlist. Unknown opcodes are refused by default.
/// </summary>
public sealed class OpcodeSafetyPolicy
{
    /// <summary>First byte of every request frame (RESEARCH_NOTES §3). Custom-header frames use it too (§7.4).</summary>
    public const byte RequestMagic = Framing.FrameLayout.RequestMagic;

    private const int MagicOffset = 0;
    private const int OpcodeOffset = 1;

    private readonly HashSet<byte> allowedOpcodes;

    /// <summary>Creates a policy from an allowlist.</summary>
    /// <param name="allowedOpcodes">Opcodes that may be sent. Must not contain a forbidden opcode.</param>
    /// <exception cref="ArgumentException">The allowlist contains a forbidden opcode.</exception>
    public OpcodeSafetyPolicy(IEnumerable<Opcode> allowedOpcodes)
    {
        ArgumentNullException.ThrowIfNull(allowedOpcodes);
        this.allowedOpcodes = allowedOpcodes.Select(opcode => (byte)opcode).ToHashSet();
        RejectForbiddenEntries(this.allowedOpcodes);
    }

    /// <summary>Checks one outgoing report payload.</summary>
    /// <param name="reportPayload">The report bytes after the report ID.</param>
    /// <returns>Whether it may be sent, and why.</returns>
    public PacketVerdict Evaluate(ReadOnlySpan<byte> reportPayload)
    {
        if (reportPayload.Length <= OpcodeOffset)
        {
            return PacketVerdict.Deny($"report is too short ({reportPayload.Length} bytes) to carry an opcode");
        }

        if (reportPayload[MagicOffset] != RequestMagic)
        {
            return PacketVerdict.Deny($"byte 0 is 0x{reportPayload[MagicOffset]:X2}, not the request magic 0x{RequestMagic:X2}");
        }

        var opcode = reportPayload[OpcodeOffset];
        if (ForbiddenOpcodes.GetReason(opcode) is { } forbiddenReason)
        {
            return PacketVerdict.Deny($"opcode 0x{opcode:X2} is forbidden: {forbiddenReason}");
        }

        return allowedOpcodes.Contains(opcode)
            ? PacketVerdict.Allow($"opcode 0x{opcode:X2} is allowlisted")
            : PacketVerdict.Deny($"opcode 0x{opcode:X2} is not in the active allowlist");
    }

    /// <summary>Throws unless the report payload is allowed.</summary>
    /// <param name="reportPayload">The report bytes after the report ID.</param>
    /// <exception cref="UnsafePacketException">The policy refuses the report.</exception>
    public void EnsureAllowed(ReadOnlySpan<byte> reportPayload)
    {
        var verdict = Evaluate(reportPayload);
        if (!verdict.IsAllowed)
        {
            throw new UnsafePacketException(verdict.Reason);
        }
    }

    private static void RejectForbiddenEntries(IEnumerable<byte> opcodes)
    {
        var forbidden = opcodes.Where(ForbiddenOpcodes.IsForbidden).ToList();
        if (forbidden.Count > 0)
        {
            var listed = string.Join(", ", forbidden.Select(opcode => $"0x{opcode:X2}"));
            throw new ArgumentException($"Allowlist contains forbidden opcodes: {listed}", "allowedOpcodes");
        }
    }
}
