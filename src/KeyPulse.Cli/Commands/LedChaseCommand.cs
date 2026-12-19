using KeyPulse.Core.Layouts;
using KeyPulse.Core.Lighting;
using KeyPulse.Device.Commands;
using KeyPulse.Device.Logging;

namespace KeyPulse.Cli.Commands;

/// <summary>
/// Implements <c>keypulse chase</c>: lights one key at a time, in layout order, over the 2.4G stream,
/// so the LED order can be checked by eye. Writes no settings.
/// </summary>
internal sealed class LedChaseCommand(ControlCollectionLocator locator)
{
    private static readonly RgbColor LitColor = new(0xFF, 0xFF, 0xFF);

    public async Task<int> ExecuteAsync(
        KeyboardLayout layout, TimeSpan stepDuration, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        try
        {
            using var connection = await LiveStreamConnection.TryOpenAsync(locator, packetLog, output, cancellationToken);
            if (connection is null)
            {
                return 1;
            }

            for (var position = 0; position < layout.Keys.Count; position++)
            {
                var key = layout.Keys[position];
                output.WriteLine($"{position + 1,2}/{layout.Keys.Count}  {key.Name}");
                await LiveFrameLoop.HoldAsync(connection.Client, FrameWithOneKeyLit(layout.Keys.Count, position), stepDuration, cancellationToken);
            }

            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }

    private static RgbColor[] FrameWithOneKeyLit(int ledCount, int litPosition)
    {
        var colors = Enumerable.Repeat(RgbColor.Black, ledCount).ToArray();
        colors[litPosition] = LitColor;
        return colors;
    }
}
