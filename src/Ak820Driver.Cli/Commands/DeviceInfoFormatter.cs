using System.Text;
using Ak820Driver.Device.Commands;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Cli.Commands;

/// <summary>Formats a <see cref="DeviceInfoReading"/> as an aligned field list plus the raw bytes.</summary>
internal sealed class DeviceInfoFormatter
{
    private const int LabelWidth = 20;

    public string Format(DeviceInfoReading reading)
    {
        var text = new StringBuilder();
        foreach (var (label, value) in DescribeFields(reading.Info))
        {
            text.AppendLine($"  {label.PadRight(LabelWidth)} {value}");
        }

        text.AppendLine($"  {"raw payload".PadRight(LabelWidth)} {Convert.ToHexString(reading.RawPayload.ToArray())}");
        return text.ToString();
    }

    private static IEnumerable<(string Label, string Value)> DescribeFields(DeviceInfo info)
    {
        yield return ("vendor / product", $"{info.VendorId:X4}:{info.ProductId:X4}");
        yield return ("firmware", $"{info.FirmwareVersion} (0x{info.FirmwareVersionRaw:X4})");
        yield return ("external version", info.ExternalVersion ?? "none");
        yield return ("manufacturer", info.Manufacturer.ToString());
        yield return ("product", info.Product.ToString());
        yield return ("sensor", $"0x{info.Sensor:X4}");
        yield return ("work mode", info.WorkMode.ToString());
        yield return ("battery", $"{info.BatteryLevel} (charge status {info.ChargeStatus})");
        yield return ("profile", $"{info.CurrentProfile} of {info.MaxProfile}");
        yield return ("frame version", info.FrameVersion.ToString());
        yield return ("lighting version", info.LightingVersion.ToString());
        yield return ("macro space", info.IsMacroSpaceSizeReported ? $"{info.MacroSpaceSize} bytes" : "not reported");
        yield return ("rom size", info.RomSize.ToString());
        yield return ("tft max frames", info.TftMaxFrames.ToString());
        yield return ("gif max frames", info.GifMaxFrames.ToString());
        yield return ("led max frames", info.LedMaxFrames.ToString());
        yield return ("tft direction", $"0x{info.TftDirection:X2}");
        yield return ("tft byte order", info.TftColorByteOrder.ToString());
        yield return ("material count", info.MaterialCount.ToString());
        yield return ("firmware status", info.FirmwareStatus.ToString());
    }
}
