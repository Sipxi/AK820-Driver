using Ak820Driver.Core.Audio;

namespace Ak820Driver.Audio.Analysis;

/// <summary>
/// Turns the latest window of mono samples into <see cref="AudioFeatures"/>: smoothed, self-normalizing
/// band energies, loudness, bass, beats and silence. Call once per rendered frame.
/// </summary>
public sealed class AudioAnalyzer
{
    private const double BassCutoffFrequency = 150;
    private const float SilenceRms = 0.0005f;
    private const float BandNoiseFloor = 0.002f;
    private const float LevelNoiseFloor = 0.01f;
    private static readonly TimeSpan SilenceHold = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Attack = TimeSpan.FromMilliseconds(15);

    private readonly SpectrumAnalyzer spectrum;
    private readonly float[] rawBands;
    private readonly AdaptiveGain[] bandGains;
    private readonly ExponentialSmoother[] bandSmoothers;
    private readonly AdaptiveGain levelGain = AdaptiveGain.WithDefaults(LevelNoiseFloor);
    private readonly ExponentialSmoother levelSmoother = new(Attack, AnalyzerTuning.Default.Release);
    private readonly ExponentialSmoother bassSmoother = new(Attack, AnalyzerTuning.Default.Release);
    private readonly BeatDetector beatDetector;
    private readonly bool[] isBassBand;
    private readonly int bassBandCount;
    private TimeSpan quietFor = SilenceHold;
    private AnalyzerTuning tuning = AnalyzerTuning.Default;

    /// <param name="sampleRate">Sample rate of the input.</param>
    /// <param name="bandCount">Number of log-spaced bands.</param>
    /// <param name="updatesPerSecond">How often <see cref="Analyze"/> is called; sizes the beat history.</param>
    /// <param name="windowLength">Samples per window, a power of two.</param>
    public AudioAnalyzer(int sampleRate, int bandCount, int updatesPerSecond, int windowLength = 2048)
    {
        spectrum = new SpectrumAnalyzer(windowLength, sampleRate, bandCount);
        rawBands = new float[bandCount];
        bandGains = Enumerable.Range(0, bandCount).Select(_ => AdaptiveGain.WithDefaults(BandNoiseFloor)).ToArray();
        bandSmoothers = Enumerable.Range(0, bandCount).Select(_ => new ExponentialSmoother(Attack, AnalyzerTuning.Default.Release)).ToArray();
        isBassBand = Enumerable.Range(0, bandCount).Select(band => band == 0 || spectrum.BandCenterFrequency(band) < BassCutoffFrequency).ToArray();
        bassBandCount = isBassBand.Count(isBass => isBass);
        beatDetector = new BeatDetector(historyLength: Math.Max(2, updatesPerSecond), minimumGap: TimeSpan.FromMilliseconds(200));
    }

    /// <summary>Sensitivity and release; safe to replace from another thread between frames.</summary>
    public AnalyzerTuning Tuning
    {
        get => Volatile.Read(ref tuning);
        set => Volatile.Write(ref tuning, (value ?? throw new ArgumentNullException(nameof(value))).Clamped());
    }

    /// <summary>Samples needed per call.</summary>
    public int WindowLength => spectrum.WindowLength;

    /// <summary>Number of bands in the result.</summary>
    public int BandCount => spectrum.BandCount;

    /// <summary>Analyzes the latest window.</summary>
    /// <param name="samples">Exactly <see cref="WindowLength"/> mono samples, newest last.</param>
    /// <param name="elapsed">Time since the previous call.</param>
    /// <returns>The features for this moment.</returns>
    public AudioFeatures Analyze(ReadOnlySpan<float> samples, TimeSpan elapsed)
    {
        var currentTuning = Tuning;
        ApplyRelease(currentTuning.Release);
        var rms = RootMeanSquare(samples);
        quietFor = rms < SilenceRms ? quietFor + elapsed : TimeSpan.Zero;

        spectrum.Analyze(samples, rawBands);
        var bands = new float[rawBands.Length];
        var bassSum = 0f;
        for (var band = 0; band < bands.Length; band++)
        {
            var normalized = bandGains[band].Normalize(rawBands[band], elapsed, currentTuning.Sensitivity);
            bands[band] = bandSmoothers[band].Update(normalized, elapsed);
            bassSum += isBassBand[band] ? normalized : 0;
        }

        var bass = bassSum / bassBandCount;
        var isBeat = beatDetector.Update(bass, elapsed);
        var level = levelSmoother.Update(levelGain.Normalize(rms, elapsed, currentTuning.Sensitivity), elapsed);
        return new AudioFeatures(bands, level, bassSmoother.Update(bass, elapsed), isBeat, quietFor >= SilenceHold);
    }

    private void ApplyRelease(TimeSpan release)
    {
        foreach (var smoother in bandSmoothers)
        {
            smoother.Release = release;
        }

        levelSmoother.Release = release;
        bassSmoother.Release = release;
    }

    private static float RootMeanSquare(ReadOnlySpan<float> samples)
    {
        var sumOfSquares = 0.0;
        foreach (var sample in samples)
        {
            sumOfSquares += sample * sample;
        }

        return (float)Math.Sqrt(sumOfSquares / samples.Length);
    }
}
