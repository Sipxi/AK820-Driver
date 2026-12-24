namespace Ak820Driver.Core.Profiles;

/// <summary>The lighting a profile asks for. It never changes what the keyboard stores.</summary>
/// <param name="Source">What lights the keys.</param>
/// <param name="Mode">Name of the music effect or live mode; empty for the keyboard's own lighting.</param>
/// <param name="Palette">Name of the palette; empty keeps the usual one.</param>
public sealed record ProfileLighting(LightingSource Source, string Mode = "", string Palette = "")
{
    /// <summary>Puts this lighting on top of the usual selection.</summary>
    /// <param name="usual">What is shown without a profile.</param>
    /// <returns>The usual selection with only the profile's choices replaced.</returns>
    public LightingSelection ApplyTo(LightingSelection usual)
    {
        ArgumentNullException.ThrowIfNull(usual);
        return Source switch
        {
            LightingSource.Music => usual with
            {
                Source = Source,
                MusicEffect = ValueOr(Mode, usual.MusicEffect),
                MusicPalette = ValueOr(Palette, usual.MusicPalette),
            },
            LightingSource.Live => usual with
            {
                Source = Source,
                LiveMode = ValueOr(Mode, usual.LiveMode),
                LivePalette = ValueOr(Palette, usual.LivePalette),
            },
            _ => usual with { Source = LightingSource.Keyboard },
        };
    }

    private static string ValueOr(string value, string fallback) => string.IsNullOrEmpty(value) ? fallback : value;
}
