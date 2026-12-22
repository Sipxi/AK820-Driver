using System.Diagnostics;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Framing;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>ak820 frame --cable</c>: sends a live frame with every key in one color over the USB
/// per-key stream (0x32), once or every 50 ms like the driver. Waits for the answer to every chunk and
/// stops as soon as the keyboard goes quiet. Writes no settings.
/// </summary>
internal sealed class SendWiredTestFrameCommand(ControlCollectionLocator locator)
{
    /// <summary>Product number of the ANSI music v2 config, reported over the cable too.</summary>
    private const ushort Ak820ProAnsiProduct = 70;

    private const byte RgbStreamLightingVersion = 1;

    private const int MaxMissedFramesInARow = 3;

    /// <summary>Longer than the driver's 50 ms so a slow first answer is still seen and timed; no resend.</summary>
    private static readonly ResponsePolicy ObservingPolicy = new(TimeSpan.FromMilliseconds(200), MaxRetries: 0);

    /// <summary>The driver's 50 ms per chunk. A missed chunk drops the frame instead of being resent.</summary>
    private static readonly ResponsePolicy StreamingPolicy = new(TimeSpan.FromMilliseconds(50), MaxRetries: 0);

    public async Task<int> ExecuteAsync(RgbColor color, TimeSpan hold, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        if (locator.Find(ConnectionTarget.Wired)?.ControlCollection is not { } controlCollection)
        {
            output.WriteLine("No AK820 on the cable. Plug it in and run 'ak820 list' to check.");
            return 1;
        }

        try
        {
            using var transport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.WiredLiveFrameStream), packetLog);
            var client = new CommandClient(transport);
            var info = (await new KeyboardQueries(client).GetDeviceInfoAsync(ResponsePolicy.Default, cancellationToken)).Info;
            output.WriteLine($"Firmware {info.FirmwareVersion}, product {info.Product}, lighting version {info.LightingVersion}, frame version {info.FrameVersion}.");
            if (info.Product != Ak820ProAnsiProduct || info.LightingVersion != RgbStreamLightingVersion)
            {
                output.WriteLine($"Only product {Ak820ProAnsiProduct} with lighting version {RgbStreamLightingVersion} is known. Nothing sent.");
                return 1;
            }

            var keys = KnownLayouts.Ak820ProAnsi.Keys;
            var request = LiveFrameUsbCommand.Request(keys.Select(key => key.LedIndex).ToArray(), Enumerable.Repeat(color, keys.Count).ToArray());
            return hold > TimeSpan.Zero
                ? await HoldAsync(client, request, color, hold, output, cancellationToken)
                : await SendOnceAsync(client, request, color, output, cancellationToken);
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine($"Failed: {exception.Message} Nothing more sent.");
            return 1;
        }
    }

    private static async Task<int> SendOnceAsync(CommandClient client, TransferRequest request, RgbColor color, TextWriter output, CancellationToken cancellationToken)
    {
        var elapsed = Stopwatch.StartNew();
        var responses = await client.ExecuteAsync(request, ObservingPolicy, cancellationToken);
        output.WriteLine($"Frame in {color} sent; all {responses.Count} chunks answered in {elapsed.Elapsed.TotalMilliseconds:F1} ms:");
        foreach (var response in responses)
        {
            output.WriteLine($"  opcode 0x{response.Opcode:X2}, length {response.LengthOrType}, address {response.Address}");
        }

        return 0;
    }

    private static async Task<int> HoldAsync(
        CommandClient client, TransferRequest request, RgbColor color, TimeSpan hold, TextWriter output, CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(LiveFrameLoop.DriverFrameInterval);
        var sinceStart = Stopwatch.StartNew();
        var frameTime = new Stopwatch();
        int answered = 0, missed = 0, missedInARow = 0;
        var slowest = TimeSpan.Zero;
        var total = TimeSpan.Zero;
        while (sinceStart.Elapsed < hold)
        {
            frameTime.Restart();
            try
            {
                await client.ExecuteAsync(request, StreamingPolicy, cancellationToken);
                answered++;
                missedInARow = 0;
                total += frameTime.Elapsed;
                slowest = TimeSpan.FromTicks(Math.Max(slowest.Ticks, frameTime.Elapsed.Ticks));
            }
            catch (DeviceTimeoutException)
            {
                missed++;
                if (++missedInARow >= MaxMissedFramesInARow)
                {
                    output.WriteLine($"The keyboard stopped answering after {answered} frames; stopped.");
                    return 1;
                }
            }

            await timer.WaitForNextTickAsync(cancellationToken);
        }

        var average = answered > 0 ? total / answered : TimeSpan.Zero;
        output.WriteLine(
            $"Held {color} for {sinceStart.Elapsed.TotalSeconds:F1} s: {answered} frames answered, {missed} dropped, " +
            $"{answered / sinceStart.Elapsed.TotalSeconds:F1} FPS, frame round trip average {average.TotalMilliseconds:F1} ms, slowest {slowest.TotalMilliseconds:F1} ms.");
        return 0;
    }
}
