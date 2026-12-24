using Ak820Driver.App.Services.Live;
using Ak820Driver.Core.Profiles;

namespace Ak820Driver.App.ViewModels;

/// <summary>A lighting choice of a profile as shown in the picker.</summary>
public sealed record ProfileLightingOption(LightingSource Source, string Mode, string Title, bool HasPalette)
{
    public static ProfileLightingOption KeyboardLighting { get; } = new(LightingSource.Keyboard, string.Empty, "Keyboard's own lighting", false);

    public static IReadOnlyList<ProfileLightingOption> Create(IEnumerable<EffectOption> musicEffects, IEnumerable<LiveMode> liveModes) =>
    [
        KeyboardLighting,
        .. musicEffects.Select(option => new ProfileLightingOption(LightingSource.Music, option.Effect.Name, $"Music: {option.Title}", true)),
        .. liveModes.Select(mode => new ProfileLightingOption(LightingSource.Live, mode.Name, $"Live: {mode.Title}", mode.Name == LiveModes.RipplesName)),
    ];
}
