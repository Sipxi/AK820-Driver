using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>keypulse chase</c>: lights one key at a time over the 2.4G stream, in layout order
/// or in a chosen order, so the LED order can be checked by eye. Writes no settings.
/// </summary>
internal sealed class LedChaseCommand(ControlCollectionLocator locator)
{
    private static readonly RgbColor LitColor = new(0xFF, 0xFF, 0xFF);

    public async Task<int> ExecuteAsync(
        KeyboardLayout layout, IReadOnlyList<int> positions, TimeSpan stepDuration, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        try
        {
            using var connection = await LiveStreamOpener.OpenAsync(locator, packetLog, output, cancellationToken);
            if (connection is null)
            {
                return 1;
            }

            for (var step = 0; step < positions.Count; step++)
            {
                var position = positions[step];
                output.WriteLine($"{step + 1,2}/{positions.Count}  {layout.Keys[position].Name}");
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
