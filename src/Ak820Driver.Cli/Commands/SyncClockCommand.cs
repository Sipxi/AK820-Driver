using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Cli.Commands;

/// <summary>Implements <c>ak820 clock sync</c>: sends the PC time to the keyboard screen once, without retries.</summary>
internal sealed class SyncClockCommand(ControlCollectionLocator locator)
{
    private static readonly ResponsePolicy SingleAttempt = ResponsePolicy.Default with { MaxRetries = 0 };

    public async Task<int> ExecuteAsync(ConnectionTarget target, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        if (locator.Find(target)?.ControlCollection is not { } controlCollection)
        {
            output.WriteLine($"No AK820 found on the {target.ToString().ToLowerInvariant()} connection. Run 'ak820 list' to see what is attached.");
            return 1;
        }

        try
        {
            using var transport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.ScreenClockWrite), packetLog);
            var localTime = DateTime.Now;
            await new CommandClient(transport).ExecuteAsync(SetScreenClockCommand.Request(localTime), SingleAttempt, cancellationToken);
            output.WriteLine($"Sent {localTime:yyyy-MM-dd HH:mm:ss}; the keyboard answered.");
            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }
}
