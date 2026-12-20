using KeyPulse.Core.Layouts;
using KeyPulse.Core.Lighting;
using KeyPulse.Device.Commands;
using KeyPulse.Device.Discovery;
using KeyPulse.Device.Logging;
using KeyPulse.Effects.Rendering;
using KeyPulse.Effects.Typing;

namespace KeyPulse.Cli.Commands;

/// <summary>
/// Implements <c>keypulse typing-demo</c>: runs the dark-on-press effect over the live stream and
/// presses keys itself (A, S, D, F, ...) so the effect can be checked without a keyboard hook.
/// </summary>
internal sealed class TypingDemoCommand(ControlCollectionLocator locator)
{
    private static readonly string[] DemoKeys = ["A", "S", "D", "F", "G", "H", "J", "K", "L"];
    private static readonly TimeSpan PressInterval = TimeSpan.FromMilliseconds(700);

    public async Task<int> ExecuteAsync(KeyboardLayout layout, RgbColor color, int framesPerSecond, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        try
        {
            using var connection = await LiveStreamOpener.OpenAsync(locator, packetLog, output, cancellationToken);
            if (connection is null)
            {
                return 1;
            }

            var effect = new DarkOnPressEffect { Color = color };
            using (var session = new LiveEffectSession(layout, effect, new Dongle24GFrameSink(connection.Client), framesPerSecond))
            {
                session.Start();
                foreach (var keyName in DemoKeys)
                {
                    await Task.Delay(PressInterval, cancellationToken);
                    output.WriteLine($"press {keyName}");
                    effect.OnKeyPressed(layout.IndexOf(keyName));
                }

                await Task.Delay(PressInterval, cancellationToken);
            }

            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }
}
