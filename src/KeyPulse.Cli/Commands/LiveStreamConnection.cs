using KeyPulse.Device.Commands;
using KeyPulse.Device.Logging;
using KeyPulse.Device.Transport;
using KeyPulse.Protocol.Safety;

namespace KeyPulse.Cli.Commands;

/// <summary>
/// An open dongle connection allowed to send only the 2.4G per-key stream, after device info has
/// confirmed the board matches the ANSI music v2 config the stream was verified on.
/// </summary>
internal sealed class LiveStreamConnection : IDisposable
{
    /// <summary>Product number of config "3141-65274-2.4G Dongle-1-70" (ANSI, music v2).</summary>
    private const ushort Ak820ProAnsiProduct = 70;

    private const byte RgbStreamLightingVersion = 1;

    private readonly IHidTransport transport;

    private LiveStreamConnection(IHidTransport transport)
    {
        this.transport = transport;
        Client = new CommandClient(transport);
    }

    public CommandClient Client { get; }

    /// <summary>Opens the dongle and checks device info; returns null and explains why when it cannot stream.</summary>
    public static async Task<LiveStreamConnection?> TryOpenAsync(
        ControlCollectionLocator locator, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        var detection = locator.Find(ConnectionTarget.Dongle);
        if (detection?.ControlCollection is not { } controlCollection)
        {
            output.WriteLine("No AK820 dongle found. Run 'keypulse list' to see what is attached.");
            return null;
        }

        var connection = new LiveStreamConnection(
            HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.LiveFrameStream), packetLog));
        try
        {
            var info = (await new KeyboardQueries(connection.Client).GetDeviceInfoAsync(ResponsePolicy.Default, cancellationToken)).Info;
            if (info.Product == Ak820ProAnsiProduct && info.LightingVersion == RgbStreamLightingVersion)
            {
                return connection;
            }

            output.WriteLine($"Refusing: product {info.Product}, lighting version {info.LightingVersion}; only product {Ak820ProAnsiProduct} with lighting version {RgbStreamLightingVersion} is known.");
        }
        catch
        {
            connection.Dispose();
            throw;
        }

        connection.Dispose();
        return null;
    }

    public void Dispose() => transport.Dispose();
}
