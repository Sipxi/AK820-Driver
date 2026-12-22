using Ak820Driver.Core.Layouts;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Streaming;
using Ak820Driver.Device.Tests.Fakes;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol;

namespace Ak820Driver.Device.Tests.Streaming;

public sealed class LiveStreamConnectionTests
{
    [Fact]
    public async Task Over_the_cable_the_wired_control_collection_opens_with_the_wired_allowlist_and_streams_with_0x32()
    {
        var opener = OpenerFor(TestKeyboards.WiredControlPage, TestKeyboards.DeviceInfo());
        var locator = new ControlCollectionLocator(new FixedCollectionEnumerator(TestKeyboards.Wired));

        var result = await LiveStreamConnection.TryOpenAsync(ConnectionTarget.Wired, locator, opener, StreamPermissions.DesktopApp, CancellationToken.None);

        using var connection = Assert.IsType<LiveStreamConnection>(result.Connection);
        Assert.Equal(ConnectionTarget.Wired, connection.Target);
        Assert.Equal((TestKeyboards.WiredControlPage, StreamPermissions.DesktopApp.Wired), Assert.Single(opener.Opened));
        Assert.Contains(Opcode.GetLedData, opener.Opened[0].AllowedOpcodes);
        Assert.DoesNotContain(Opcode.SetMusicData24G64Byte, opener.Opened[0].AllowedOpcodes);
        Assert.IsType<UsbFrameSink>(connection.CreateFrameSink(KnownLayouts.Ak820ProAnsi, TimeProvider.System));
    }

    [Fact]
    public async Task Over_the_dongle_the_stream_is_the_2_4G_one()
    {
        var opener = OpenerFor(TestKeyboards.DongleControlPage, TestKeyboards.DeviceInfo());
        var locator = new ControlCollectionLocator(new FixedCollectionEnumerator(TestKeyboards.Dongle));

        var result = await LiveStreamConnection.TryOpenAsync(ConnectionTarget.Dongle, locator, opener, StreamPermissions.DesktopApp, CancellationToken.None);

        using var connection = Assert.IsType<LiveStreamConnection>(result.Connection);
        Assert.Equal(StreamPermissions.DesktopApp.Dongle, Assert.Single(opener.Opened).AllowedOpcodes);
        Assert.IsType<Dongle24GFrameSink>(connection.CreateFrameSink(KnownLayouts.Ak820ProAnsi, TimeProvider.System));
    }

    [Fact]
    public async Task An_unknown_board_is_refused_over_the_cable_too()
    {
        var opener = OpenerFor(TestKeyboards.WiredControlPage, TestKeyboards.DeviceInfo(product: 71));
        var locator = new ControlCollectionLocator(new FixedCollectionEnumerator(TestKeyboards.Wired));

        var result = await LiveStreamConnection.TryOpenAsync(ConnectionTarget.Wired, locator, opener, StreamPermissions.DesktopApp, CancellationToken.None);

        Assert.Null(result.Connection);
        Assert.Contains("Product 71", result.FailureReason);
    }

    [Fact]
    public async Task Without_a_cable_nothing_is_opened()
    {
        var opener = OpenerFor(TestKeyboards.WiredControlPage, TestKeyboards.DeviceInfo());
        var locator = new ControlCollectionLocator(new FixedCollectionEnumerator(TestKeyboards.Dongle));

        var result = await LiveStreamConnection.TryOpenAsync(ConnectionTarget.Wired, locator, opener, StreamPermissions.DesktopApp, CancellationToken.None);

        Assert.Null(result.Connection);
        Assert.Empty(opener.Opened);
    }

    private static RecordingTransportOpener OpenerFor(ushort controlPage, byte[] deviceInfo) =>
        new(new Dictionary<ushort, IHidTransport>
        {
            [controlPage] = new SimulatedKeyboard().WithMemory((byte)Opcode.GetDeviceInfo, deviceInfo),
        });
}
