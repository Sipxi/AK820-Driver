using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>ak820 screen test-info</c>: sends the driver's screen system info once, with values easy
/// to spot, to find out whether the firmware has a page that shows them. RAM data, like the clock.
/// </summary>
internal sealed class ScreenTestInfoCommand(ControlCollectionLocator locator)
{
    /// <summary>The driver's own timeout, no resend.</summary>
    private static readonly ResponsePolicy SingleAttempt = ResponsePolicy.Default with { MaxRetries = 0 };

    public static ScreenSystemInfo TestValues { get; } = new(
        CpuUsage: 42, CpuTemperature: 55, GpuUsage: 17, GpuTemperature: 48,
        OutdoorTemperature: 21, OutdoorMaximum: 25, OutdoorMinimum: 12, WeatherCode: 0, Humidity: 63);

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
            var responses = await new CommandClient(transport).ExecuteAsync(SetScreenSystemInfoCommand.Request(TestValues), SingleAttempt, cancellationToken);
            output.WriteLine($"Sent {TestValues}.");
            output.WriteLine($"The keyboard answered: {Convert.ToHexString(responses[0].Payload.Span[..Math.Min(24, responses[0].Payload.Length)])}");
            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }
}
