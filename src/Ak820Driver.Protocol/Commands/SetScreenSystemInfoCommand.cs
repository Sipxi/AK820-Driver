using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Commands;

/// <summary>Values the firmware draws on its system info screen page.</summary>
/// <param name="CpuUsage">CPU load, 0–100 %.</param>
/// <param name="CpuTemperature">CPU temperature, °C.</param>
/// <param name="GpuUsage">GPU load, 0–100 %.</param>
/// <param name="GpuTemperature">GPU temperature, °C.</param>
/// <param name="OutdoorTemperature">Current outdoor temperature, °C.</param>
/// <param name="OutdoorMaximum">Today's highest outdoor temperature, °C.</param>
/// <param name="OutdoorMinimum">Today's lowest outdoor temperature, °C.</param>
/// <param name="WeatherCode">The driver's weather code, 0–23.</param>
/// <param name="Humidity">Outdoor humidity, 0–100 %.</param>
public sealed record ScreenSystemInfo(
    int CpuUsage, int CpuTemperature, int GpuUsage, int GpuTemperature,
    int OutdoorTemperature, int OutdoorMaximum, int OutdoorMinimum, int WeatherCode, int Humidity);

/// <summary>
/// Builds the official driver's <c>setTftScreenInfo</c>: <c>SET_TEMPORARY_COMMAND_DATA</c> (0x34) with
/// system and weather values in a 24-byte transfer, marker 0x5A at byte 6 (RESEARCH_NOTES §12). Values
/// outside the driver's ranges are clamped.
/// </summary>
public static class SetScreenSystemInfoCommand
{
    /// <summary>Content size the official driver sends.</summary>
    public const int ContentSize = 24;

    private const byte SystemInfoMarker = 0x5A;
    private const int MarkerOffset = 6;
    private const int ValuesOffset = 12;
    private const int MaxWeatherCode = 23;

    /// <summary>The request that sends the values.</summary>
    /// <param name="info">The values.</param>
    /// <returns>The transfer request.</returns>
    public static TransferRequest Request(ScreenSystemInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        var payload = new byte[ContentSize];
        payload[MarkerOffset] = SystemInfoMarker;
        byte[] values =
        [
            Percent(info.CpuUsage), Temperature(info.CpuTemperature),
            Percent(info.GpuUsage), Temperature(info.GpuTemperature),
            Temperature(info.OutdoorTemperature), Temperature(info.OutdoorMaximum), Temperature(info.OutdoorMinimum),
            (byte)Math.Clamp(info.WeatherCode, 0, MaxWeatherCode), Percent(info.Humidity),
        ];
        values.CopyTo(payload, ValuesOffset);
        return new TransferRequest(Opcode.SetTemporaryCommandData, ContentSize) { Payload = payload };
    }

    private static byte Percent(int value) => (byte)Math.Clamp(value, 0, 100);

    private static byte Temperature(int value) => unchecked((byte)(sbyte)Math.Clamp(value, -127, 127));
}
