namespace Ak820Driver.Device.Logging;

/// <summary>Sink for raw report traffic used for the hex debug log.</summary>
public interface IPacketLog
{
    /// <summary>Records one report.</summary>
    /// <param name="direction">Whether the report was sent or received.</param>
    /// <param name="reportPayload">The report bytes without the report ID.</param>
    void Record(PacketDirection direction, ReadOnlySpan<byte> reportPayload);
}
