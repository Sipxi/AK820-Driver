namespace Ak820Driver.Audio.Tests;

/// <summary>Synthetic test signals.</summary>
internal static class Signals
{
    public const int SampleRate = 48000;

    public static float[] Sine(double frequency, int length, double amplitude = 1, int startSample = 0) =>
        Enumerable.Range(startSample, length)
            .Select(index => (float)(amplitude * Math.Sin(2 * Math.PI * frequency * index / SampleRate)))
            .ToArray();

    public static float[] Silence(int length) => new float[length];

    public static float[] Noise(int length, double amplitude, int seed = 1)
    {
        var random = new Random(seed);
        return Enumerable.Range(0, length).Select(_ => (float)(amplitude * (random.NextDouble() * 2 - 1))).ToArray();
    }
}
