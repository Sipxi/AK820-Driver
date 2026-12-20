namespace Ak820Driver.Device.Logging;

/// <summary>Discards all traffic. Used when debug logging is off.</summary>
public sealed class NullPacketLog : IPacketLog
{
    /// <summary>The shared instance.</summary>
    public static NullPacketLog Instance { get; } = new();

    private NullPacketLog()
    {
    }

    /// <inheritdoc />
    public void Record(PacketDirection direction, ReadOnlySpan<byte> reportPayload)
    {
    }
}
