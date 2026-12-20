using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Streaming;

/// <summary>Works out what the keyboard shows by itself, so music can fade back to it.</summary>
public static class RestingLighting
{
    private const double MaxDeviceBrightness = 6;

    /// <summary>
    /// The resting frame for a stored effect: its color for static mode, the per-key colors for
    /// custom mode (both scaled by the effect brightness), and black for lighting off and for
    /// animated modes, which cannot be reproduced.
    /// </summary>
    /// <param name="effect">The stored effect.</param>
    /// <param name="layout">The board, for LED order.</param>
    /// <param name="customColorsByLedIndex">Stored per-key colors, or null when not read.</param>
    /// <returns>One color per key in layout order.</returns>
    public static RgbColor[] FrameFor(LedEffect effect, KeyboardLayout layout, IReadOnlyList<RgbColor>? customColorsByLedIndex = null)
    {
        ArgumentNullException.ThrowIfNull(effect);
        ArgumentNullException.ThrowIfNull(layout);
        var brightness = effect.Brightness / MaxDeviceBrightness;
        return effect.Mode switch
        {
            LightingModeCatalog.StaticModeId =>
                Enumerable.Repeat(new RgbColor(effect.Red, effect.Green, effect.Blue).Scale(brightness), layout.Keys.Count).ToArray(),
            LightingModeCatalog.CustomModeId when customColorsByLedIndex is not null =>
                layout.Keys.Select(key => key.LedIndex < customColorsByLedIndex.Count ? customColorsByLedIndex[key.LedIndex].Scale(brightness) : RgbColor.Black).ToArray(),
            _ => new RgbColor[layout.Keys.Count],
        };
    }
}
