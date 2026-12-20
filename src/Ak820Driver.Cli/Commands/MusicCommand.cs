using System.Runtime.Versioning;
using Ak820Driver.Core.Audio;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Streaming;
using Ak820Driver.Effects;
using Ak820Driver.Effects.Rendering;

namespace Ak820Driver.Cli.Commands;

/// <summary>How <c>keypulse music</c> runs.</summary>
/// <param name="FramesPerSecond">Render rate.</param>
/// <param name="Tuning">Analyzer sensitivity and release.</param>
/// <param name="Brightness">Effect brightness, 0..1.</param>
/// <param name="Duration">Stop after this long; null runs until Ctrl+C.</param>
internal sealed record MusicOptions(int FramesPerSecond, AnalyzerTuning Tuning, double Brightness, TimeSpan? Duration);

/// <summary>
/// Implements <c>keypulse music</c>: captures what the PC plays and streams an audio-reactive effect
/// to the keyboard over the 2.4G per-key stream until stopped. Writes no settings.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class MusicCommand(ControlCollectionLocator locator)
{
    public async Task<int> ExecuteAsync(
        KeyboardLayout layout,
        IFrameEffect effect,
        MusicOptions options,
        IPacketLog packetLog,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        try
        {
            using var connection = await LiveStreamOpener.OpenAsync(locator, packetLog, output, cancellationToken);
            if (connection is null)
            {
                return 1;
            }

            var storedEffect = await connection.ReadStoredEffectAsync(cancellationToken);
            using var session = new MusicSession(
                layout, new Dongle24GFrameSink(connection.Client), RestingLighting.FrameFor(storedEffect, layout), effect, options.FramesPerSecond)
            {
                Tuning = options.Tuning,
                Brightness = options.Brightness,
            };
            session.DeviceStarted += deviceName => output.WriteLine($"Listening to: {deviceName}");

            using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            if (options.Duration is { } runTime)
            {
                stop.CancelAfter(runTime);
            }

            output.WriteLine($"Effect '{effect.Name}' at {options.FramesPerSecond} FPS, sensitivity {options.Tuning.Sensitivity:0.##}, brightness {options.Brightness:P0}. " +
                (options.Duration is null ? "Ctrl+C to stop." : $"Running for {options.Duration.Value.TotalSeconds:F0} s."));
            var statistics = await session.RunUntilCancelledAsync(stop.Token);
            output.WriteLine($"Stopped: {statistics}.");
            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }
}
