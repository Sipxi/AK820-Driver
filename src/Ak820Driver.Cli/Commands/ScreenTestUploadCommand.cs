using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Screen;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Screen;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>ak820 screen test-pattern</c> and <c>test-animation</c>: reads device info over the cable,
/// then uploads generated test frames to the screen. Replaces the picture the keyboard shows; it cannot be
/// read back first.
/// </summary>
internal sealed class ScreenTestUploadCommand(ControlCollectionLocator controlLocator, ScreenCollectionLocator screenLocator)
{
    public async Task<int> ExecuteAsync(IReadOnlyList<ScreenFrame> frames, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        var screen = new WiredScreen(controlLocator, screenLocator, new GuardedHidTransportOpener(packetLog));
        try
        {
            var info = await screen.ReadInfoAsync(cancellationToken);
            output.WriteLine($"Firmware {info.FirmwareVersion}, up to {info.MaxFrames} frames, byte order {info.ByteOrder}.");
            if (frames.Count > info.MaxFrames)
            {
                output.WriteLine($"The keyboard takes at most {info.MaxFrames} frames, got {frames.Count}. Nothing sent.");
                return 1;
            }

            var progress = new Progress<double>(share => output.Write($"\rUploading… {share:P0}   "));
            var sent = await screen.UploadAsync(frames, info, progress, cancellationToken);
            output.WriteLine();
            output.WriteLine($"Sent {sent} reports, each answered.");
            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine();
            output.WriteLine($"Failed: {exception.Message} Nothing more sent.");
            return 1;
        }
    }
}
