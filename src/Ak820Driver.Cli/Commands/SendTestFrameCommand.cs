using System.Diagnostics;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>keypulse frame</c>: sends a live frame with every key in one color over the 2.4G
/// per-key stream, once or repeatedly. Writes no settings.
/// </summary>
internal sealed class SendTestFrameCommand(ControlCollectionLocator locator)
{
    /// <summary>Lit keys in the ANSI layout (layouts/ak820pro-ansi.json).</summary>
    private const int Ak820ProAnsiLitLedCount = 81;

    /// <summary>Longer than the driver's 10 ms so a slow first answer is still seen and timed.</summary>
    private static readonly ResponsePolicy ObservingPolicy = new(TimeSpan.FromMilliseconds(200), 0);

    private static readonly TimeSpan ResponseWindow = TimeSpan.FromMilliseconds(300);

    public async Task<int> ExecuteAsync(
        RgbColor color, bool waitForEachChunk, TimeSpan hold, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        try
        {
            using var connection = await LiveStreamOpener.OpenAsync(locator, packetLog, output, cancellationToken);
            if (connection is null)
            {
                return 1;
            }

            var colors = Enumerable.Repeat(color, Ak820ProAnsiLitLedCount).ToArray();
            if (hold > TimeSpan.Zero)
            {
                var statistics = await LiveFrameLoop.HoldAsync(connection.Client, colors, hold, cancellationToken);
                output.WriteLine($"Held {color}: {statistics}.");
                return 0;
            }

            return waitForEachChunk
                ? await SendWaitingForEachChunkAsync(connection.Client, colors, output, cancellationToken)
                : await SendWithoutWaitingAsync(connection.Client, colors, output, cancellationToken);
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }

    private static async Task<int> SendWaitingForEachChunkAsync(
        CommandClient client, RgbColor[] colors, TextWriter output, CancellationToken cancellationToken)
    {
        var elapsed = Stopwatch.StartNew();
        var answered = await new LiveFrameSender(client, ObservingPolicy).TrySendAsync(colors, cancellationToken);
        output.WriteLine(answered
            ? $"Frame of {colors.Length} LEDs in {colors[0]} sent and answered in {elapsed.ElapsedMilliseconds} ms."
            : "Frame dropped: a chunk got no answer within 200 ms.");
        return answered ? 0 : 1;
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
}
