namespace Ak820Driver.App.ViewModels;

/// <summary>A Now Playing interval choice as the Screen page lists it.</summary>
/// <param name="Seconds">The interval.</param>
/// <param name="Title">Its name on the page.</param>
public sealed record IntervalOption(int Seconds, string Title)
{
    public static IntervalOption FromSeconds(int seconds) =>
        new(seconds, seconds < 60 ? $"{seconds} s" : $"{seconds / 60} min");
}
