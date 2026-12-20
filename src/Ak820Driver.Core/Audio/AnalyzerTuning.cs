namespace Ak820Driver.Core.Audio;

/// <summary>User-adjustable analyzer settings; may be replaced while music plays.</summary>
/// <param name="Sensitivity">
/// How hard the music drives the lights: 1 is neutral, 2 reaches full brightness at half the loudness,
/// 0.5 needs louder peaks. Range <see cref="MinimumSensitivity"/>..<see cref="MaximumSensitivity"/>.
/// </param>
/// <param name="Release">How long lights take to fall back after a hit; longer is smoother, shorter is snappier.</param>
public sealed record AnalyzerTuning(double Sensitivity, TimeSpan Release)
{
    /// <summary>Lowest allowed sensitivity.</summary>
    public const double MinimumSensitivity = 0.25;

    /// <summary>Highest allowed sensitivity.</summary>
    public const double MaximumSensitivity = 4;

    /// <summary>Neutral sensitivity and a 180 ms release.</summary>
    public static AnalyzerTuning Default { get; } = new(1, TimeSpan.FromMilliseconds(180));

    /// <summary>A copy with every value inside its allowed range.</summary>
    /// <returns>The clamped tuning.</returns>
    public AnalyzerTuning Clamped() => this with
    {
        Sensitivity = Math.Clamp(Sensitivity, MinimumSensitivity, MaximumSensitivity),
        Release = TimeSpan.FromMilliseconds(Math.Clamp(Release.TotalMilliseconds, 20, 2000)),
    };
}
