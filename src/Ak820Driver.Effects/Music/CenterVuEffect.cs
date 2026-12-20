using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Effects.Music;

/// <summary>
/// A level meter that grows from the middle of the board outward, the palette's low end in the
/// center and its high end at the edges when the music peaks.
/// </summary>
public sealed class CenterVuEffect : IFrameEffect, IDrawsOwnBackground
{
    /// <inheritdoc />
    public string Name => "vu";

    /// <inheritdoc />
    public RgbColor[] Render(EffectFrameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var keys = context.Layout.Keys;
        var maxColumn = keys.Max(key => key.Column);
        var center = maxColumn / 2.0;
        var reach = context.Audio.Level * (center + 1);

        return keys.Select(key =>
        {
            var distance = Math.Abs(key.Column - center);
            var fill = Math.Clamp(reach - distance, 0, 1);
            return context.OverBackground(context.ToneAtLevel(distance / Math.Max(1, center)), fill);
        }).ToArray();
    }
}
