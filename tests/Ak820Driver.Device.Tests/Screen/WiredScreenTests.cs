using Ak820Driver.Core.Devices;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Screen;
using Ak820Driver.Device.Tests.Fakes;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol;
using Ak820Driver.Protocol.Safety;
using Ak820Driver.Protocol.Screen;

namespace Ak820Driver.Device.Tests.Screen;

public sealed class WiredScreenTests
{
    private const ushort WiredAnsiProductId = 0x880D;
    private const ushort ControlPage = 0xFF68;
    private const ushort ScreenPage = 0xFF67;
    private const int ScreenReportLength = 4104;

    private static readonly HidCollectionInfo[] WiredKeyboard =
    [
        FixedCollectionEnumerator.Collection(WiredAnsiProductId, ScreenPage, outputLength: ScreenReportLength + 1),
        FixedCollectionEnumerator.Collection(WiredAnsiProductId, ControlPage, outputLength: 65),
    ];

    [Fact]
    public void Without_a_cable_the_screen_is_not_attached()
    {
        var screen = CreateScreen(new FixedCollectionEnumerator(), new RecordingTransportOpener(new Dictionary<ushort, IHidTransport>()));

        Assert.False(screen.IsAttached());
    }

    [Fact]
    public async Task Reading_info_without_a_cable_says_to_plug_it_in()
    {
        var screen = CreateScreen(new FixedCollectionEnumerator(), new RecordingTransportOpener(new Dictionary<ushort, IHidTransport>()));

        await Assert.ThrowsAsync<CableNotConnectedException>(() => screen.ReadInfoAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Info_comes_from_device_info_read_with_only_the_info_opcode_allowed()
    {
        var opener = CreateOpener(DeviceInfoPayload(maxFrames: 132, byteOrder: 0), new SimulatedScreen(ScreenReportLength));
        var screen = CreateScreen(new FixedCollectionEnumerator(WiredKeyboard), opener);

        var info = await screen.ReadInfoAsync(CancellationToken.None);

        Assert.Equal(new WiredScreenInfo("1.20", 132, ScreenByteOrder.LowByteFirst), info);
        var opened = Assert.Single(opener.Opened);
        Assert.Equal(ControlPage, opened.UsagePage);
        Assert.Equal(OpcodeAllowlists.DeviceInfoOnly, opened.AllowedOpcodes);
    }

    [Fact]
    public async Task A_keyboard_without_a_screen_is_refused()
    {
        var payload = DeviceInfoPayload(maxFrames: 132, byteOrder: 0);
        payload[28] = 0xFF;
        var screen = CreateScreen(new FixedCollectionEnumerator(WiredKeyboard), CreateOpener(payload, new SimulatedScreen(ScreenReportLength)));

        await Assert.ThrowsAsync<InvalidDataException>(() => screen.ReadInfoAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Upload_sends_every_report_to_the_screen_collection_with_only_the_upload_opcode_allowed()
    {
        var simulatedScreen = new SimulatedScreen(ScreenReportLength);
        var opener = CreateOpener(DeviceInfoPayload(maxFrames: 132, byteOrder: 0), simulatedScreen);
        var screen = CreateScreen(new FixedCollectionEnumerator(WiredKeyboard), opener);
        var sent = await screen.UploadAsync([BlackFrame()], KnownInfo, null, CancellationToken.None);

        Assert.Equal(9, sent);
        Assert.Equal(9, simulatedScreen.WrittenReports.Count);
        Assert.All(simulatedScreen.WrittenReports, report => Assert.Equal((byte)Opcode.SetTftUserAnimation, report[1]));
        Assert.Equal([(ScreenPage, OpcodeAllowlists.ScreenUpload)], opener.Opened);
    }

    [Fact]
    public async Task More_frames_than_the_keyboard_takes_are_refused_before_anything_reaches_the_screen()
    {
        var simulatedScreen = new SimulatedScreen(ScreenReportLength);
        var screen = CreateScreen(new FixedCollectionEnumerator(WiredKeyboard), CreateOpener(DeviceInfoPayload(maxFrames: 2, byteOrder: 0), simulatedScreen));

        await Assert.ThrowsAsync<ArgumentException>(() => screen.UploadAsync([BlackFrame(), BlackFrame(), BlackFrame()], KnownInfo with { MaxFrames = 2 }, null, CancellationToken.None));

        Assert.Empty(simulatedScreen.WrittenReports);
    }

    private static WiredScreenInfo KnownInfo => new("1.20", 132, ScreenByteOrder.LowByteFirst);

    private static WiredScreen CreateScreen(IHidCollectionEnumerator enumerator, IHidTransportOpener opener) =>
        new(new ControlCollectionLocator(enumerator), new ScreenCollectionLocator(enumerator), opener);

    private static RecordingTransportOpener CreateOpener(byte[] deviceInfoPayload, SimulatedScreen simulatedScreen) =>
        new(new Dictionary<ushort, IHidTransport>
        {
            [ControlPage] = new SimulatedKeyboard().WithMemory((byte)Opcode.GetDeviceInfo, deviceInfoPayload),
            [ScreenPage] = simulatedScreen,
        });

    private static byte[] DeviceInfoPayload(ushort maxFrames, byte byteOrder)
    {
        var payload = new byte[48];
        payload[6] = 0x0D;
        payload[7] = 0x88;
        payload[8] = 0x20;
        payload[9] = 0x01;
        payload[22] = (byte)maxFrames;
        payload[23] = (byte)(maxFrames >> 8);
        payload[35] = byteOrder;
        return payload;
    }

    private static ScreenFrame BlackFrame() => new(new RgbColor[ScreenGeometry.PixelCount], TimeSpan.Zero);
}
