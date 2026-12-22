namespace Ak820Driver.Core.Settings;

/// <summary>Screen page settings.</summary>
/// <param name="NowPlayingEnabled">Whether the screen follows the playing track.</param>
/// <param name="NowPlayingIntervalSeconds">Shortest time between two Now Playing updates.</param>
/// <param name="LastPicturePath">The picture the user last uploaded, to bring back after Now Playing.</param>
/// <param name="LastPictureFit">How that picture was fitted: "Crop" or "Fit".</param>
public sealed record ScreenSettings(
    bool NowPlayingEnabled = false,
    int NowPlayingIntervalSeconds = 30,
    string? LastPicturePath = null,
    string LastPictureFit = "Crop")
{
    /// <summary>The choices offered for the interval, in seconds.</summary>
    public static IReadOnlyList<int> IntervalChoices { get; } = [30, 60, 120, 300];

    /// <summary>Defaults.</summary>
    public static ScreenSettings Default { get; } = new();
}
