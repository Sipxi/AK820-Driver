using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Cli.Commands;

/// <summary>Implements <c>ak820 screen home</c>: over the cable, asks the keyboard to show its screen home page once.</summary>
internal sealed class ScreenHomeCommand(ControlCollectionLocator locator)
{
    private static readonly ResponsePolicy SingleAttempt = ResponsePolicy.Default with { MaxRetries = 0 };

    public async Task<int> ExecuteAsync(IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        if (locator.Find(ConnectionTarget.Wired)?.ControlCollection is not { } controlCollection)
        {
            output.WriteLine("Plug the keyboard in by cable: the screen page is switched only over USB.");
            return 1;
        }

        try
        {
            using var transport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.ScreenPageWrite), packetLog);
            await new CommandClient(transport).ExecuteAsync(SetScreenPageCommand.HomePage(), SingleAttempt, cancellationToken);
            output.WriteLine("Sent screen page 0; the keyboard answered.");
            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }
}
