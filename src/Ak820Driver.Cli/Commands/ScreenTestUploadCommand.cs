using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Safety;
using Ak820Driver.Protocol.Screen;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>ak820 screen test-pattern</c> and <c>test-animation</c>: reads device info over the cable,
/// then uploads generated test frames to the screen. Replaces the picture the keyboard shows; it cannot be
/// read back first.
/// </summary>
internal sealed class ScreenTestUploadCommand(ControlCollectionLocator controlLocator, ScreenCollectionLocator screenLocator)
{
    private const byte NoScreen = 0xFF;

    public async Task<int> ExecuteAsync(IReadOnlyList<ScreenFrame> frames, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        var controlCollection = controlLocator.Find(ConnectionTarget.Wired)?.ControlCollection;
        var screenCollection = screenLocator.FindWired();
        if (controlCollection is null || screenCollection is null)
        {
            output.WriteLine("Plug the keyboard in by cable: the screen takes pictures only over USB.");
            return 1;
        }

        try
        {
            using var controlTransport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.DeviceInfoOnly), packetLog);
            var info = (await new KeyboardQueries(new CommandClient(controlTransport)).GetDeviceInfoAsync(ResponsePolicy.Default, cancellationToken)).Info;
            if (info.TftDirection == NoScreen || info.TftColorByteOrder > (byte)ScreenByteOrder.HighByteFirst)
            {
                output.WriteLine($"Unexpected screen info: direction {info.TftDirection}, byte order {info.TftColorByteOrder}. Nothing sent.");
                return 1;
            }

            var byteOrder = (ScreenByteOrder)info.TftColorByteOrder;
            output.WriteLine($"Firmware {info.FirmwareVersion}, up to {info.TftMaxFrames} frames, byte order {byteOrder}.");
            if (frames.Count > info.TftMaxFrames)
            {
                output.WriteLine($"The keyboard takes at most {info.TftMaxFrames} frames, got {frames.Count}. Nothing sent.");
                return 1;
            }

            using var screenTransport = HidTransportFactory.Open(screenCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.ScreenUpload), packetLog);
            var uploader = new ScreenUploader(new CommandClient(screenTransport));
            var progress = new Progress<double>(share => output.Write($"\rUploading… {share:P0}   "));
            var sent = await uploader.UploadAsync(frames, byteOrder, screenTransport.OutputReportLength, progress, cancellationToken);
            output.WriteLine();
            output.WriteLine($"Sent {sent} reports, each answered.");
            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException)
        {
            output.WriteLine();
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }
}
