using Ak820Driver.Core.Devices;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Streaming;

/// <summary>
/// An open connection to the keyboard over the dongle or the cable, guarded by an opcode allowlist,
/// after device info has confirmed the board matches the ANSI music v2 config the streams were verified on.
/// It knows which live stream its connection uses: 0x3C over the dongle, 0x32 over the cable.
/// </summary>
public sealed class LiveStreamConnection : IDisposable
{
    /// <summary>Product number of config "3141-65274-2.4G Dongle-1-70" (ANSI, music v2); the cable reports it too.</summary>
    private const ushort Ak820ProAnsiProduct = 70;

    private const byte RgbStreamLightingVersion = 1;

    private readonly IHidTransport transport;

    private LiveStreamConnection(IHidTransport transport, DeviceInfo info, HidCollectionInfo controlCollection, ConnectionTarget target)
    {
        this.transport = transport;
        Client = new CommandClient(transport);
        Info = info;
        ControlCollection = controlCollection;
        Target = target;
    }

    /// <summary>The HID collection the connection talks to.</summary>
    public HidCollectionInfo ControlCollection { get; }

    /// <summary>Cable or dongle.</summary>
    public ConnectionTarget Target { get; }

    /// <summary>The command client on the guarded transport.</summary>
    public CommandClient Client { get; }

    /// <summary>Device info read when the connection was opened.</summary>
    public DeviceInfo Info { get; }

    /// <summary>Opens the dongle with live-frame permissions only, as the CLI streaming commands need.</summary>
    /// <param name="locator">Finds the dongle.</param>
    /// <param name="packetLog">Packet log.</param>
    /// <param name="cancellationToken">Cancels opening.</param>
    /// <returns>The connection, or the reason it cannot stream.</returns>
    /// <exception cref="DeviceTimeoutException">The keyboard did not answer device info.</exception>
    public static Task<LiveStreamOpenResult> TryOpenAsync(ControlCollectionLocator locator, IPacketLog packetLog, CancellationToken cancellationToken) =>
        TryOpenAsync(ConnectionTarget.Dongle, locator, new GuardedHidTransportOpener(packetLog), StreamPermissions.LiveFramesOnly, cancellationToken);

    /// <summary>Opens a connection and checks device info.</summary>
    /// <param name="target">Cable or dongle.</param>
    /// <param name="locator">Finds the control collection.</param>
    /// <param name="opener">Opens the collection.</param>
    /// <param name="permissions">What the connection may send.</param>
    /// <param name="cancellationToken">Cancels opening.</param>
    /// <returns>The connection, or the reason it cannot stream.</returns>
    /// <exception cref="DeviceTimeoutException">The keyboard did not answer device info.</exception>
    public static async Task<LiveStreamOpenResult> TryOpenAsync(
        ConnectionTarget target, ControlCollectionLocator locator, IHidTransportOpener opener, StreamPermissions permissions, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(locator);
        ArgumentNullException.ThrowIfNull(opener);
        ArgumentNullException.ThrowIfNull(permissions);
        if (locator.Find(target)?.ControlCollection is not { } controlCollection)
        {
            return LiveStreamOpenResult.Failed(target == ConnectionTarget.Wired ? "No AK820 on the cable." : "No AK820 dongle found.");
        }

        var transport = opener.Open(controlCollection, permissions.For(target));
        try
        {
            var info = (await new KeyboardQueries(new CommandClient(transport)).GetDeviceInfoAsync(ResponsePolicy.Default, cancellationToken)
                .ConfigureAwait(false)).Info;
            if (info.Product == Ak820ProAnsiProduct && info.LightingVersion == RgbStreamLightingVersion)
            {
                return LiveStreamOpenResult.Opened(new LiveStreamConnection(transport, info, controlCollection, target));
            }

            transport.Dispose();
            return LiveStreamOpenResult.Failed(
                $"Product {info.Product} with lighting version {info.LightingVersion} is not supported; only product {Ak820ProAnsiProduct} with lighting version {RgbStreamLightingVersion} is verified.");
        }
        catch
        {
            transport.Dispose();
            throw;
        }
    }

    /// <summary>Creates the frame sink for this connection's live stream.</summary>
    /// <param name="layout">The board layout; frames list colors in its key order.</param>
    /// <param name="timeProvider">Clock the cable sink measures silence with.</param>
    /// <returns>The sink.</returns>
    public IFrameSink CreateFrameSink(KeyboardLayout layout, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return Target == ConnectionTarget.Wired
            ? new UsbFrameSink(Client, layout.Keys.Select(key => key.LedIndex).ToArray(), timeProvider)
            : new Dongle24GFrameSink(Client);
    }

    /// <summary>Reads the effect the keyboard shows by itself.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The stored LED effect.</returns>
    public async Task<LedEffect> ReadStoredEffectAsync(CancellationToken cancellationToken)
    {
        var payload = await new KeyboardQueries(Client).ReadRegionAsync(KeyboardMemoryRegions.LedEffect, ResponsePolicy.Default, cancellationToken)
            .ConfigureAwait(false);
        return LedEffectCodec.Decode(payload);
    }

    /// <inheritdoc />
    public void Dispose() => transport.Dispose();
}

/// <summary>Outcome of <see cref="LiveStreamConnection.TryOpenAsync(ConnectionTarget, ControlCollectionLocator, IHidTransportOpener, StreamPermissions, CancellationToken)"/>.</summary>
/// <param name="Connection">The open connection, or null.</param>
/// <param name="FailureReason">Why no connection was opened, or null.</param>
public sealed record LiveStreamOpenResult(LiveStreamConnection? Connection, string? FailureReason)
{
    internal static LiveStreamOpenResult Opened(LiveStreamConnection connection) => new(connection, null);

    internal static LiveStreamOpenResult Failed(string reason) => new(null, reason);
}
