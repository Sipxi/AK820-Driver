using System.Runtime.Versioning;
using KeyPulse.Audio.Analysis;
using KeyPulse.Audio.Capture;
using KeyPulse.Core.Audio;
using KeyPulse.Core.Layouts;
using KeyPulse.Device.Commands;
using KeyPulse.Device.Logging;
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
    private const int BandCount = 16;
    private const int HistoryCapacity = 1 << 15;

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
            using var connection = await LiveStreamConnection.TryOpenAsync(locator, packetLog, output, cancellationToken);
            if (connection is null)
            {
                return 1;
            }

            var storedEffect = await new LedEffectWriter(connection.Client, new KeyboardQueries(connection.Client))
                .ReadAsync(ResponsePolicy.Default, cancellationToken);
            var transition = SilenceTransition.WithDefaults(RestingLighting.FrameFor(storedEffect, layout.Keys.Count));

            var history = new SampleHistory(HistoryCapacity);
            using var capture = new LoopbackCapture(history);
            capture.DeviceStarted += deviceName => output.WriteLine($"Listening to: {deviceName}");
            capture.Start();

            var analysis = new LatestAudioAnalysis(history, BandCount, options.FramesPerSecond, options.Tuning);
            using var clock = new HighResolutionFrameClock(options.FramesPerSecond);
            var loop = new MusicRenderLoop(layout, effect, analysis.Analyze, new Dongle24GFrameSink(connection.Client), clock, transition)
            {
                Brightness = options.Brightness,
            };

            using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            if (options.Duration is { } runTime)
            {
                stop.CancelAfter(runTime);
            }

            output.WriteLine($"Effect '{effect.Name}' at {options.FramesPerSecond} FPS, sensitivity {options.Tuning.Sensitivity:0.##}, brightness {options.Brightness:P0}. " +
                (options.Duration is null ? "Ctrl+C to stop." : $"Running for {options.Duration.Value.TotalSeconds:F0} s."));
            var statistics = await Task.Factory.StartNew(() => loop.Run(stop.Token), TaskCreationOptions.LongRunning);
            output.WriteLine($"Stopped: {statistics}.");
            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }

    /// <summary>Analyzes the newest audio window; rebuilds the analyzer when the capture sample rate changes.</summary>
    private sealed class LatestAudioAnalysis(SampleHistory history, int bandCount, int updatesPerSecond, AnalyzerTuning tuning)
    {
        private AudioAnalyzer? analyzer;
        private int analyzerSampleRate;
        private float[] window = [];

        public AudioFeatures Analyze(TimeSpan elapsed)
        {
            var sampleRate = history.SampleRate;
            if (sampleRate == 0)
            {
                return AudioFeatures.Silence(bandCount);
            }

            if (analyzer is null || sampleRate != analyzerSampleRate)
            {
                analyzer = new AudioAnalyzer(sampleRate, bandCount, updatesPerSecond) { Tuning = tuning };
                analyzerSampleRate = sampleRate;
                window = new float[analyzer.WindowLength];
            }

            history.CopyLatest(window);
            return analyzer.Analyze(window, elapsed);
        }
    }
}
