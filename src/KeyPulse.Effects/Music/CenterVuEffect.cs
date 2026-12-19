using KeyPulse.Core.Lighting;

namespace KeyPulse.Effects.Music;

/// <summary>
/// A level meter that grows from the middle of the board outward: green in the center, yellow,
/// then red at the edges when the music peaks.
/// </summary>
public sealed class CenterVuEffect : IFrameEffect
{
    private const double CenterHue = 120;
    private const double EdgeHue = 0;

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
            var hue = CenterHue + (EdgeHue - CenterHue) * distance / Math.Max(1, center);
            return RgbColor.FromHsv(hue, 1, fill);
        }).ToArray();
    }
}
