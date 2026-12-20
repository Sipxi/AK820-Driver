using Ak820Driver.Core.Devices;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Device.Streaming;

/// <summary>
/// An open dongle connection allowed to send only the 2.4G per-key stream (plus device info and the
/// stored effect), after device info has confirmed the board matches the ANSI music v2 config the
/// stream was verified on.
/// </summary>
public sealed class LiveStreamConnection : IDisposable
{
    /// <summary>Product number of config "3141-65274-2.4G Dongle-1-70" (ANSI, music v2).</summary>
    private const ushort Ak820ProAnsiProduct = 70;

    private const byte RgbStreamLightingVersion = 1;

    private readonly IHidTransport transport;

    private LiveStreamConnection(IHidTransport transport, DeviceInfo info, HidCollectionInfo controlCollection)
    {
        this.transport = transport;
        Client = new CommandClient(transport);
        Info = info;
        ControlCollection = controlCollection;
    }

    /// <summary>The HID collection the connection talks to.</summary>
    public HidCollectionInfo ControlCollection { get; }

    /// <summary>The command client on the guarded transport.</summary>
    public CommandClient Client { get; }

    /// <summary>Device info read when the connection was opened.</summary>
    public DeviceInfo Info { get; }

    /// <summary>Opens the dongle and checks device info.</summary>
    /// <param name="locator">Finds the dongle.</param>
    /// <param name="packetLog">Packet log.</param>
    /// <param name="cancellationToken">Cancels opening.</param>
    /// <param name="allowedOpcodes">
    /// What the connection may send; <see cref="OpcodeAllowlists.LiveFrameStream"/> when null.
    /// It must include device info, the LED effect read and the stream.
    /// </param>
    /// <returns>The connection, or the reason it cannot stream.</returns>
    /// <exception cref="DeviceTimeoutException">The keyboard did not answer device info.</exception>
    public static async Task<LiveStreamOpenResult> TryOpenAsync(
        ControlCollectionLocator locator, IPacketLog packetLog, CancellationToken cancellationToken, IReadOnlySet<Opcode>? allowedOpcodes = null)
    {
        ArgumentNullException.ThrowIfNull(locator);
        var detection = locator.Find(ConnectionTarget.Dongle);
        if (detection?.ControlCollection is not { } controlCollection)
        {
            return LiveStreamOpenResult.Failed("No AK820 dongle found.");
        }

        var transport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(allowedOpcodes ?? OpcodeAllowlists.LiveFrameStream), packetLog);
        try
        {
            var info = (await new KeyboardQueries(new CommandClient(transport)).GetDeviceInfoAsync(ResponsePolicy.Default, cancellationToken)
                .ConfigureAwait(false)).Info;
            if (info.Product == Ak820ProAnsiProduct && info.LightingVersion == RgbStreamLightingVersion)
            {
                return LiveStreamOpenResult.Opened(new LiveStreamConnection(transport, info, controlCollection));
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

/// <summary>Outcome of <see cref="LiveStreamConnection.TryOpenAsync"/>.</summary>
/// <param name="Connection">The open connection, or null.</param>
/// <param name="FailureReason">Why no connection was opened, or null.</param>
public sealed record LiveStreamOpenResult(LiveStreamConnection? Connection, string? FailureReason)
{
    internal static LiveStreamOpenResult Opened(LiveStreamConnection connection) => new(connection, null);

    internal static LiveStreamOpenResult Failed(string reason) => new(null, reason);
}
