using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Protocol.Tests.Commands;

public sealed class GetDeviceInfoCommandTests
{
    [Fact]
    public void Fields_are_read_from_their_documented_offsets()
    {
        var payload = new byte[GetDeviceInfoCommand.PayloadLength];
        payload[1] = 1;
        WriteUInt16(payload, 2, 3072);
        WriteUInt16(payload, 4, 0x0C45);
        WriteUInt16(payload, 6, 0x880D);
        WriteUInt16(payload, 8, 0x0107);
        WriteUInt16(payload, 12, 1);
        WriteUInt16(payload, 14, 70);
        payload[17] = 85;
        WriteUInt16(payload, 22, 30);
        payload[28] = 0xFF;
        payload[30] = 1;
        payload[31] = 1;
        WriteUInt16(payload, 36, 0xFFFF);
        payload[38] = 4;

        var info = GetDeviceInfoCommand.Decode(payload);

        Assert.True(info.IsMacroSpaceSizeReported);
        Assert.Equal(3072, info.MacroSpaceSize);
        Assert.Equal(0x0C45, info.VendorId);
        Assert.Equal(0x880D, info.ProductId);
        Assert.Equal("1.07", info.FirmwareVersion);
        Assert.Equal(1, info.Manufacturer);
        Assert.Equal(70, info.Product);
        Assert.Equal(85, info.BatteryLevel);
        Assert.Equal(30, info.TftMaxFrames);
        Assert.Equal(0xFF, info.TftDirection);
        Assert.Equal(1, info.FrameVersion);
        Assert.Equal(1, info.LightingVersion);
        Assert.Null(info.ExternalVersion);
        Assert.Equal(4, info.MaterialCount);
    }

    [Fact]
    public void External_version_is_formatted_when_present()
    {
        var payload = new byte[GetDeviceInfoCommand.PayloadLength];
        WriteUInt16(payload, 36, 0x0138);

        Assert.Equal("1.38", GetDeviceInfoCommand.Decode(payload).ExternalVersion);
    }

    [Fact]
    public void Short_payload_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => GetDeviceInfoCommand.Decode(new byte[47]));
    }

    [Theory]
    [InlineData(0x0107, "1.07")]
    [InlineData(0x0116, "1.16")]
    [InlineData(0x1000, "10.00")]
    public void Versions_are_formatted_like_the_official_driver(int rawVersion, string expected)
    {
        Assert.Equal(expected, VersionFormatter.Format((ushort)rawVersion));
    }

    private static void WriteUInt16(byte[] payload, int offset, int value)
    {
        payload[offset] = (byte)value;
        payload[offset + 1] = (byte)(value >> 8);
    }
}
