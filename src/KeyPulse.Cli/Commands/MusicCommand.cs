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
        KeyboardLayout layout, IFrameEffect effect, int framesPerSecond, TimeSpan? duration, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        try
        {
            using var connection = await LiveStreamConnection.TryOpenAsync(locator, packetLog, output, cancellationToken);
            if (connection is null)
            {
                return 1;
            }

            var history = new SampleHistory(HistoryCapacity);
            using var capture = new LoopbackCapture(history);
            capture.DeviceStarted += deviceName => output.WriteLine($"Listening to: {deviceName}");
            capture.Start();

            var analysis = new LatestAudioAnalysis(history, BandCount, framesPerSecond);
            using var clock = new HighResolutionFrameClock(framesPerSecond);
            var loop = new MusicRenderLoop(layout, effect, analysis.Analyze, new Dongle24GFrameSink(connection.Client), clock);

            using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            if (duration is { } runTime)
            {
                stop.CancelAfter(runTime);
            }

            output.WriteLine($"Effect '{effect.Name}' at {framesPerSecond} FPS. {(duration is null ? "Ctrl+C to stop." : $"Running for {duration.Value.TotalSeconds:F0} s.")}");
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
    private sealed class LatestAudioAnalysis(SampleHistory history, int bandCount, int updatesPerSecond)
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
                analyzer = new AudioAnalyzer(sampleRate, bandCount, updatesPerSecond);
                analyzerSampleRate = sampleRate;
                window = new float[analyzer.WindowLength];
            }

            history.CopyLatest(window);
            return analyzer.Analyze(window, elapsed);
        }
    }
}
