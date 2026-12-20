using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>keypulse sweep</c>: a soft vertical bar slides across the board at a fixed speed, so
/// the frame rate shows as smooth or stepped motion. Prints the achieved FPS. Writes no settings.
/// </summary>
internal sealed class SweepCommand(ControlCollectionLocator locator)
{
    private const double ColumnsPerSecond = 10;
    private const double BarHalfWidthInColumns = 1.5;
    private static readonly RgbColor BarColor = new(0x00, 0xA0, 0xFF);

    public async Task<int> ExecuteAsync(
        KeyboardLayout layout, int framesPerSecond, TimeSpan duration, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        try
        {
            using var connection = await LiveStreamOpener.OpenAsync(locator, packetLog, output, cancellationToken);
            if (connection is null)
            {
                return 1;
            }

            var columnCount = layout.Keys.Max(key => key.Column) + 1;
            var statistics = await LiveFrameLoop.RunAsync(
                connection.Client,
                sinceStart => RenderBar(layout, BarCenter(sinceStart, columnCount)),
                TimeSpan.FromSeconds(1.0 / framesPerSecond),
                duration,
                cancellationToken);
            output.WriteLine($"Target {framesPerSecond} FPS: {statistics}.");
            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }

    private static double BarCenter(TimeSpan sinceStart, int columnCount)
    {
        var travel = columnCount + 2 * BarHalfWidthInColumns;
        return sinceStart.TotalSeconds * ColumnsPerSecond % travel - BarHalfWidthInColumns;
    }

    private static RgbColor[] RenderBar(KeyboardLayout layout, double barCenter) =>
        layout.Keys.Select(key => Scale(BarColor, 1 - Math.Abs(key.Column - barCenter) / BarHalfWidthInColumns)).ToArray();

    private static RgbColor Scale(RgbColor color, double intensity)
    {
        var clamped = Math.Clamp(intensity, 0, 1);
        return new RgbColor((byte)(color.Red * clamped), (byte)(color.Green * clamped), (byte)(color.Blue * clamped));
    }
}
