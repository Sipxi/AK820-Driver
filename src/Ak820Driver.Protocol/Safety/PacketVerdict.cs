namespace Ak820Driver.Protocol.Safety;

/// <summary>Outcome of checking an outgoing report against an <see cref="OpcodeSafetyPolicy"/>.</summary>
/// <param name="IsAllowed">Whether the report may be written.</param>
/// <param name="Reason">Why it was denied, or a short confirmation when allowed.</param>
public readonly record struct PacketVerdict(bool IsAllowed, string Reason)
{
    /// <summary>Creates an allowing verdict.</summary>
    /// <param name="reason">Short confirmation text.</param>
    /// <returns>The verdict.</returns>
    public static PacketVerdict Allow(string reason) => new(true, reason);

    /// <summary>Creates a denying verdict.</summary>
    /// <param name="reason">Why the report is refused.</param>
    /// <returns>The verdict.</returns>
    public static PacketVerdict Deny(string reason) => new(false, reason);
}
