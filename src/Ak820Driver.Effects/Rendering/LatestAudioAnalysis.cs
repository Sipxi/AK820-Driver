using Ak820Driver.Audio.Analysis;
using Ak820Driver.Audio.Capture;
using Ak820Driver.Core.Audio;

namespace Ak820Driver.Effects.Rendering;

/// <summary>
/// Analyzes the newest window of captured audio once per frame. Rebuilds the analyzer when the
/// capture sample rate changes, e.g. after switching from headphones to speakers.
/// </summary>
/// <param name="history">Captured samples.</param>
/// <param name="bandCount">Number of spectrum bands.</param>
/// <param name="updatesPerSecond">Frame rate; sizes the beat history.</param>
public sealed class LatestAudioAnalysis(SampleHistory history, int bandCount, int updatesPerSecond)
{
    private AudioAnalyzer? analyzer;
    private int analyzerSampleRate;
    private float[] window = [];
    private AnalyzerTuning tuning = AnalyzerTuning.Default;

    /// <summary>Sensitivity and release; safe to change from another thread.</summary>
    public AnalyzerTuning Tuning
    {
        get => Volatile.Read(ref tuning);
        set => Volatile.Write(ref tuning, (value ?? throw new ArgumentNullException(nameof(value))).Clamped());
    }

    /// <summary>Analyzes the latest audio. Call from the render thread only.</summary>
    /// <param name="elapsed">Time since the previous call.</param>
    /// <returns>The features, or silence before any audio arrived.</returns>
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

        analyzer.Tuning = Tuning;
        history.CopyLatest(window);
        return analyzer.Analyze(window, elapsed);
    }
}
