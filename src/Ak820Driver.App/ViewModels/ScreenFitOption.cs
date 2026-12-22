using Ak820Driver.Imaging;

namespace Ak820Driver.App.ViewModels;

/// <summary>A crop-or-fit choice as the Screen page lists it.</summary>
/// <param name="Fit">The choice.</param>
/// <param name="Title">Its name on the page.</param>
public sealed record ScreenFitOption(ScreenFit Fit, string Title)
{
    public static IReadOnlyList<ScreenFitOption> All { get; } = [new(ScreenFit.Crop, "Crop"), new(ScreenFit.Fit, "Fit")];
}
