using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Commands;

/// <summary>
/// Builds the screen clock setter: <c>SET_TEMPORARY_COMMAND_DATA</c> (0x34) with a 10-byte time payload in
/// a 24-byte transfer, like the official driver's <c>setTftDateTime</c> (RESEARCH_NOTES §10).
/// </summary>
public static class SetScreenClockCommand
{
    /// <summary>Content size the official driver declares; the bytes after the time are zero.</summary>
    public const int ContentSize = 24;

    private const byte ScreenClockMarker = 0x5A;
    private const byte DateTimeKind = 0x01;

    /// <summary>The request that sets the clock.</summary>
    /// <param name="localTime">The time to show. The year is sent as two digits, Sunday as weekday 0.</param>
    /// <returns>The transfer request.</returns>
    public static TransferRequest Request(DateTime localTime)
    {
        var payload = new byte[ContentSize];
        payload[0] = ScreenClockMarker;
        payload[1] = DateTimeKind;
        payload[2] = ScreenClockMarker;
        payload[3] = (byte)(localTime.Year % 100);
        payload[4] = (byte)localTime.Month;
        payload[5] = (byte)localTime.Day;
        payload[6] = (byte)localTime.Hour;
        payload[7] = (byte)localTime.Minute;
        payload[8] = (byte)localTime.Second;
        payload[9] = (byte)localTime.DayOfWeek;
        return new TransferRequest(Opcode.SetTemporaryCommandData, ContentSize) { Payload = payload };
    }
}
