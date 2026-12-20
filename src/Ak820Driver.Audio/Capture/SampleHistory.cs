namespace Ak820Driver.Audio.Capture;

/// <summary>
/// Thread-safe ring buffer with the most recent mono samples. The capture thread appends,
/// the render loop copies out the latest window.
/// </summary>
public sealed class SampleHistory
{
    private readonly Lock gate = new();
    private readonly float[] samples;
    private int writePosition;

    /// <param name="capacity">Samples kept; at least one analysis window.</param>
    public SampleHistory(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        samples = new float[capacity];
    }

    /// <summary>Sample rate of the stored samples; changes when the capture device changes.</summary>
    public int SampleRate { get; private set; }

    /// <summary>Forgets old samples and sets the rate of the samples that follow.</summary>
    /// <param name="sampleRate">The new sample rate.</param>
    public void Reset(int sampleRate)
    {
        lock (gate)
        {
            Array.Clear(samples);
            writePosition = 0;
            SampleRate = sampleRate;
        }
    }

    /// <summary>Appends samples, overwriting the oldest.</summary>
    /// <param name="newSamples">Mono samples in -1..1.</param>
    public void Append(ReadOnlySpan<float> newSamples)
    {
        lock (gate)
        {
            foreach (var sample in newSamples)
            {
                samples[writePosition] = sample;
                writePosition = (writePosition + 1) % samples.Length;
            }
        }
    }

    /// <summary>Copies the newest samples, oldest first, into the destination.</summary>
    /// <param name="destination">Receives the latest <c>destination.Length</c> samples.</param>
    public void CopyLatest(Span<float> destination)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(destination.Length, samples.Length);
        lock (gate)
        {
            var start = (writePosition - destination.Length + samples.Length) % samples.Length;
            for (var index = 0; index < destination.Length; index++)
            {
                destination[index] = samples[(start + index) % samples.Length];
            }
        }
    }
}
