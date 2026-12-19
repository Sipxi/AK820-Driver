using System.Runtime.Versioning;
using KeyPulse.Core.Audio;
using KeyPulse.Core.Layouts;
using KeyPulse.Device.Commands;
using KeyPulse.Device.Discovery;
using KeyPulse.Device.Logging;
using KeyPulse.Device.Streaming;
using KeyPulse.Effects;
using KeyPulse.Effects.Rendering;

namespace KeyPulse.Cli.Commands;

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
                layout, new Dongle24GFrameSink(connection.Client), RestingLighting.FrameFor(storedEffect, layout.Keys.Count), effect, options.FramesPerSecond)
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
