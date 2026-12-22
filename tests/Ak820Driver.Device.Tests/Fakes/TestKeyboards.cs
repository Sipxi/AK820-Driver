using Ak820Driver.Core.Devices;

namespace Ak820Driver.Device.Tests.Fakes;

/// <summary>HID collections and device info of the AK820 Pro as the tests need them.</summary>
internal static class TestKeyboards
{
    public const ushort WiredControlPage = 0xFF68;
    public const ushort DongleControlPage = 0xFF60;

    public static HidCollectionInfo[] Wired { get; } =
    [
        FixedCollectionEnumerator.Collection(0x880D, 0xFF67, outputLength: 4105),
        FixedCollectionEnumerator.Collection(0x880D, WiredControlPage, outputLength: 65),
    ];

    public static HidCollectionInfo[] Dongle { get; } =
    [
        FixedCollectionEnumerator.Collection(0xFEFA, DongleControlPage, outputLength: 65),
        FixedCollectionEnumerator.Collection(0xFEFA, 0xFF59, outputLength: 65),
    ];

    /// <summary>Device info of the ANSI board: product 70, lighting version 1, firmware 1.20.</summary>
    public static byte[] DeviceInfo(ushort product = 70, byte lightingVersion = 1)
    {
        var payload = new byte[48];
        payload[8] = 0x20;
        payload[9] = 0x01;
        payload[14] = (byte)product;
        payload[15] = (byte)(product >> 8);
        payload[31] = lightingVersion;
        return payload;
    }
}
