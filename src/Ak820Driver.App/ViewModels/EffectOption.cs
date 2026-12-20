using Ak820Driver.Effects;

namespace Ak820Driver.App.ViewModels;

/// <summary>An effect as shown in the picker.</summary>
public sealed record EffectOption(IFrameEffect Effect, string Title, string Description)
{
    public static IReadOnlyList<EffectOption> Describe(IEnumerable<IFrameEffect> effects) =>
        effects.Select(effect => effect.Name switch
        {
            "spectrum" => new EffectOption(effect, "Spectrum", "Each column is a frequency band, bass on the left."),
            "bass" => new EffectOption(effect, "Bass pulse", "The whole board breathes with the kick."),
            "ripple" => new EffectOption(effect, "Beat ripple", "A ring spreads from the spacebar on every beat."),
            "vu" => new EffectOption(effect, "Center VU", "A level meter growing from the middle."),
            "sparkle" => new EffectOption(effect, "Sparkle", "Keys flash like sparks on the treble."),
            _ => new EffectOption(effect, effect.Name, string.Empty),
        }).ToArray();
}
