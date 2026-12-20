namespace Ak820Driver.Core.Audio;

/// <summary>What the analyzer heard in the latest window, normalized for driving effects.</summary>
/// <param name="Bands">Energy per frequency band, low to high, each 0..1.</param>
/// <param name="Level">Overall loudness, 0..1.</param>
/// <param name="Bass">Low-frequency energy, 0..1.</param>
/// <param name="IsBeat">A beat (onset in the low end) started in this window.</param>
/// <param name="IsSilent">Nothing audible is playing.</param>
public sealed record AudioFeatures(IReadOnlyList<float> Bands, float Level, float Bass, bool IsBeat, bool IsSilent)
{
    /// <summary>Features of silence with the given number of bands.</summary>
    /// <param name="bandCount">Number of bands.</param>
    /// <returns>All-zero, silent features.</returns>
    public static AudioFeatures Silence(int bandCount) => new(new float[bandCount], 0, 0, false, true);
}
