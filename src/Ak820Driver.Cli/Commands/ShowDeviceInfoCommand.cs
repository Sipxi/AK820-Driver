using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Cli.Commands;

/// <summary>Implements <c>keypulse info</c>: sends exactly one GET_DEVICE_INFO and prints the answer.</summary>
internal sealed class ShowDeviceInfoCommand(ControlCollectionLocator locator, DeviceInfoFormatter formatter)
{
    public async Task<int> ExecuteAsync(ConnectionTarget target, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        var detection = locator.Find(target);
        if (detection?.ControlCollection is not { } controlCollection)
        {
            output.WriteLine($"No AK820 found on the {target.ToString().ToLowerInvariant()} connection. Run 'keypulse list' to see what is attached.");
            return 1;
        }

        output.WriteLine($"Reading device info from {controlCollection.VendorId:X4}:{controlCollection.ProductId:X4} ({detection.Profile})...");

        try
        {
            using var transport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.DeviceInfoOnly), packetLog);
            var queries = new KeyboardQueries(new CommandClient(transport));
            var reading = await queries.GetDeviceInfoAsync(ResponsePolicy.Slow, cancellationToken);
            output.Write(formatter.Format(reading));
            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }
}
