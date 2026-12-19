using System.Diagnostics;
using KeyPulse.Core.Lighting;
using KeyPulse.Device.Commands;
using KeyPulse.Device.Logging;
using KeyPulse.Device.Transport;
using KeyPulse.Protocol.Commands;
using KeyPulse.Protocol.Safety;

namespace KeyPulse.Cli.Commands;

/// <summary>
/// Implements <c>keypulse frame</c>: sends exactly one live frame with every key in one color over the
/// 2.4G per-key stream. Only for boards whose device info matches the music v2 ANSI config.
/// </summary>
internal sealed class SendTestFrameCommand(ControlCollectionLocator locator)
{
    /// <summary>Product number of config "3141-65274-2.4G Dongle-1-70" (ANSI, music v2).</summary>
    private const ushort Ak820ProAnsiProduct = 70;

    /// <summary>Lit keys in that config's keyList (layouts/raw-driver-configs).</summary>
    private const int Ak820ProAnsiLitLedCount = 81;

    private const byte RgbStreamLightingVersion = 1;

    /// <summary>Longer than the driver's 10 ms so a slow first answer is still seen and timed.</summary>
    private static readonly ResponsePolicy ObservingPolicy = new(TimeSpan.FromMilliseconds(200), 0);

    private static readonly TimeSpan ResponseWindow = TimeSpan.FromMilliseconds(300);

    /// <summary>The official driver's music frame interval (50 ms timer, latest frame wins).</summary>
    private static readonly TimeSpan HoldFrameInterval = TimeSpan.FromMilliseconds(50);

    public async Task<int> ExecuteAsync(RgbColor color, bool waitForEachChunk, TimeSpan hold, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        var detection = locator.Find(ConnectionTarget.Dongle);
        if (detection?.ControlCollection is not { } controlCollection)
        {
            output.WriteLine("No AK820 dongle found. Run 'keypulse list' to see what is attached.");
            return 1;
        }

        try
        {
            using var transport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.LiveFrameStream), packetLog);
            var client = new CommandClient(transport);

            var info = (await new KeyboardQueries(client).GetDeviceInfoAsync(ResponsePolicy.Default, cancellationToken)).Info;
            if (info.Product != Ak820ProAnsiProduct || info.LightingVersion != RgbStreamLightingVersion)
            {
                output.WriteLine($"Refusing: product {info.Product}, lighting version {info.LightingVersion}; only product {Ak820ProAnsiProduct} with lighting version {RgbStreamLightingVersion} is known.");
                return 1;
            }

            var colors = Enumerable.Repeat(color, Ak820ProAnsiLitLedCount).ToArray();
            if (hold > TimeSpan.Zero)
            {
                return await HoldAsync(client, colors, hold, output, cancellationToken);
            }

            if (!waitForEachChunk)
            {
                return await SendWithoutWaitingAsync(client, colors, output, cancellationToken);
            }

            var elapsed = Stopwatch.StartNew();
            var answered = await new LiveFrameSender(client, ObservingPolicy).TrySendAsync(colors, cancellationToken);
            output.WriteLine(answered
                ? $"Frame of {colors.Length} LEDs in {color} sent and answered in {elapsed.ElapsedMilliseconds} ms."
                : "Frame dropped: a chunk got no answer within 200 ms.");
            return answered ? 0 : 1;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }

    private static async Task<int> SendWithoutWaitingAsync(
        CommandClient client, RgbColor[] colors, TextWriter output, CancellationToken cancellationToken)
    {
        await client.SendWithoutWaitingAsync(MusicFrame24GCommand.Request(colors), cancellationToken);
        var responses = await client.CollectResponsesAsync(ResponseWindow, cancellationToken);
        output.WriteLine($"Frame of {colors.Length} LEDs in {colors[0]} sent without waiting; {responses.Count} response(s) within {ResponseWindow.TotalMilliseconds} ms:");
        foreach (var response in responses)
        {
            output.WriteLine($"  opcode 0x{response.Opcode:X2}, length {response.LengthOrType}, address {response.Address}");
        }

        return 0;
    }

    private static async Task<int> HoldAsync(
        CommandClient client, RgbColor[] colors, TimeSpan hold, TextWriter output, CancellationToken cancellationToken)
    {
        var request = MusicFrame24GCommand.Request(colors);
        using var timer = new PeriodicTimer(HoldFrameInterval);
        var elapsed = Stopwatch.StartNew();
        var framesSent = 0;
        do
        {
            await client.SendWithoutWaitingAsync(request, cancellationToken);
            framesSent++;
        }
        while (elapsed.Elapsed < hold && await timer.WaitForNextTickAsync(cancellationToken));

        output.WriteLine($"Held {colors[0]} for {elapsed.Elapsed.TotalSeconds:F1} s: {framesSent} frames.");
        return 0;
    }
}
