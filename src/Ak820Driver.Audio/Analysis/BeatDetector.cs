namespace Ak820Driver.Audio.Analysis;

/// <summary>
/// Finds beats as sudden rises of low-frequency energy (positive spectral flux) that stand out
/// from the recent average, with a minimum gap so one kick is not counted twice.
/// </summary>
public sealed class BeatDetector
{
    private const double ThresholdDeviations = 1.5;
    private const float MinimumFlux = 0.02f;

    private readonly Queue<float> recentFlux = new();
    private readonly int historyLength;
    private readonly TimeSpan minimumGap;
    private float previousEnergy;
    private TimeSpan sinceLastBeat = TimeSpan.MaxValue;

    /// <param name="historyLength">Number of updates the threshold averages over (about one second of updates).</param>
    /// <param name="minimumGap">Shortest time between two beats.</param>
    public BeatDetector(int historyLength, TimeSpan minimumGap)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(historyLength, 2);
        this.historyLength = historyLength;
        this.minimumGap = minimumGap;
    }

    /// <summary>Feeds the next low-band energy and reports whether a beat starts now.</summary>
    /// <param name="lowBandEnergy">Normalized low-frequency energy, 0..1.</param>
    /// <param name="elapsed">Time since the previous update.</param>
    /// <returns>True on the update where a beat starts.</returns>
    public bool Update(float lowBandEnergy, TimeSpan elapsed)
    {
        var flux = Math.Max(0f, lowBandEnergy - previousEnergy);
        previousEnergy = lowBandEnergy;
        sinceLastBeat = sinceLastBeat == TimeSpan.MaxValue ? sinceLastBeat : sinceLastBeat + elapsed;

        var isBeat = recentFlux.Count == historyLength
            && flux > MinimumFlux
            && flux > Threshold()
            && sinceLastBeat >= minimumGap;

        Remember(flux);
        if (isBeat)
        {
            sinceLastBeat = TimeSpan.Zero;
        }

        return isBeat;
    }

    private double Threshold()
    {
        var mean = recentFlux.Average();
        var variance = recentFlux.Average(value => (value - mean) * (value - mean));
        return mean + ThresholdDeviations * Math.Sqrt(variance);
    }

    private void Remember(float flux)
    {
        recentFlux.Enqueue(flux);
        if (recentFlux.Count > historyLength)
        {
            recentFlux.Dequeue();
        }
    }
}
