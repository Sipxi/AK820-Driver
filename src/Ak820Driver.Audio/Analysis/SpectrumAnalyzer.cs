using System.Numerics;

namespace Ak820Driver.Audio.Analysis;

/// <summary>Turns a window of mono samples into magnitudes of log-spaced frequency bands.</summary>
public sealed class SpectrumAnalyzer
{
    private readonly float[] hannWindow;
    private readonly Complex[] fftBuffer;
    private readonly (int FirstBin, int LastBin)[] bandBins;
    private readonly double binWidth;

    /// <param name="windowLength">Samples per analysis window; a power of two such as 2048.</param>
    /// <param name="sampleRate">Sample rate of the input.</param>
    /// <param name="bandCount">Number of bands.</param>
    /// <param name="lowestFrequency">Lower edge of the first band in Hz.</param>
    /// <param name="highestFrequency">Upper edge of the last band in Hz.</param>
    public SpectrumAnalyzer(int windowLength, int sampleRate, int bandCount, double lowestFrequency = 40, double highestFrequency = 16000)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(bandCount, 1);
        WindowLength = windowLength;
        hannWindow = CreateHannWindow(windowLength);
        fftBuffer = new Complex[windowLength];
        binWidth = (double)sampleRate / windowLength;
        bandBins = LogSpacedBands(windowLength, sampleRate, bandCount, lowestFrequency, Math.Min(highestFrequency, sampleRate / 2.0));
    }

    /// <summary>Samples the analyzer expects per call.</summary>
    public int WindowLength { get; }

    /// <summary>Number of bands written by <see cref="Analyze"/>.</summary>
    public int BandCount => bandBins.Length;

    /// <summary>Center frequency of a band in Hz.</summary>
    /// <param name="band">Band index.</param>
    /// <returns>The midpoint of the band's first and last FFT bin.</returns>
    public double BandCenterFrequency(int band) => (bandBins[band].FirstBin + bandBins[band].LastBin) / 2.0 * binWidth;

    /// <summary>Computes the RMS magnitude of every band.</summary>
    /// <param name="samples">Exactly <see cref="WindowLength"/> mono samples in -1..1.</param>
    /// <param name="bandMagnitudes">Receives <see cref="BandCount"/> values.</param>
    public void Analyze(ReadOnlySpan<float> samples, Span<float> bandMagnitudes)
    {
        if (samples.Length != WindowLength)
        {
            throw new ArgumentException($"Expected {WindowLength} samples, got {samples.Length}.", nameof(samples));
        }

        for (var index = 0; index < WindowLength; index++)
        {
            fftBuffer[index] = new Complex(samples[index] * hannWindow[index], 0);
        }

        FastFourierTransform.Forward(fftBuffer);
        for (var band = 0; band < bandBins.Length; band++)
        {
            bandMagnitudes[band] = RootMeanSquare(bandBins[band].FirstBin, bandBins[band].LastBin);
        }
    }

    private float RootMeanSquare(int firstBin, int lastBin)
    {
        var sumOfSquares = 0.0;
        for (var bin = firstBin; bin <= lastBin; bin++)
        {
            sumOfSquares += fftBuffer[bin].Magnitude * fftBuffer[bin].Magnitude;
        }

        // Scaled so a full-scale sine in a band reads about 1.
        var normalization = 4.0 / WindowLength;
        return (float)(Math.Sqrt(sumOfSquares) * normalization);
    }

    private static float[] CreateHannWindow(int length) =>
        Enumerable.Range(0, length).Select(index => (float)(0.5 - 0.5 * Math.Cos(2 * Math.PI * index / (length - 1)))).ToArray();

    private static (int FirstBin, int LastBin)[] LogSpacedBands(
        int windowLength, int sampleRate, int bandCount, double lowestFrequency, double highestFrequency)
    {
        var binWidth = (double)sampleRate / windowLength;
        var ratio = Math.Pow(highestFrequency / lowestFrequency, 1.0 / bandCount);
        var bands = new (int, int)[bandCount];
        var previousLastBin = 0;
        for (var band = 0; band < bandCount; band++)
        {
            var firstBin = Math.Max(previousLastBin + 1, (int)Math.Round(lowestFrequency * Math.Pow(ratio, band) / binWidth));
            var lastBin = Math.Max(firstBin, (int)Math.Round(lowestFrequency * Math.Pow(ratio, band + 1) / binWidth) - 1);
            lastBin = Math.Min(lastBin, windowLength / 2 - 1);
            bands[band] = (Math.Min(firstBin, lastBin), lastBin);
            previousLastBin = lastBin;
        }

        return bands;
    }
}
