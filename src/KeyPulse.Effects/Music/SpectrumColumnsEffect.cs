using KeyPulse.Core.Layouts;
using KeyPulse.Core.Lighting;

namespace KeyPulse.Effects.Music;

/// <summary>
/// Spectrum analyzer across the board: each key column is a frequency band, bass on the left,
/// and the bar grows from the bottom row upward, low end of the palette at the bottom. The brighter
/// the background, the deeper and darker the bar tones, so the bars stay readable over it.
/// </summary>
public sealed class SpectrumColumnsEffect : IFrameEffect, IDrawsOwnBackground
{
    /// <summary>At full background the bars use only this lower share of the palette.</summary>
    private const double ToneRangeAtFullBackground = 0.35;

    /// <summary>At full background the bar tones are dimmed to this share.</summary>
    private const double ToneBrightnessAtFullBackground = 0.6;

    /// <inheritdoc />
    public string Name => "spectrum";

    /// <inheritdoc />
    public RgbColor[] Render(EffectFrameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var keys = context.Layout.Keys;
        var columnCount = keys.Max(key => key.Column) + 1;
        var rowCount = keys.Max(key => key.Row) + 1;
        var bands = context.Audio.Bands;

        return keys.Select(key => ColorOf(key, BandValueForColumn(bands, key.Column, columnCount), rowCount, context)).ToArray();
    }

    private static RgbColor ColorOf(LayoutKey key, double bandValue, int rowCount, EffectFrameContext context)
    {
        var rowFromBottom = rowCount - 1 - key.Row;
        var barHeight = bandValue * rowCount;
        var fill = Math.Clamp(barHeight - rowFromBottom, 0, 1);
        var heightShare = (double)rowFromBottom / Math.Max(1, rowCount - 1);
        return RgbColor.Mix(context.BackgroundGlow, BarTone(heightShare, context), fill);
    }

    private static RgbColor BarTone(double heightShare, EffectFrameContext context)
    {
        var background = Math.Clamp(context.Background, 0, 1);
        var toneRange = 1 - (1 - ToneRangeAtFullBackground) * background;
        var toneBrightness = 1 - (1 - ToneBrightnessAtFullBackground) * background;
        return context.Colors.AtLevel(heightShare * toneRange).Scale(toneBrightness);
    }

    private static double BandValueForColumn(IReadOnlyList<float> bands, int column, int columnCount)
    {
        if (bands.Count == 0)
        {
            return 0;
        }

        var position = (double)column * (bands.Count - 1) / Math.Max(1, columnCount - 1);
        var lower = (int)Math.Floor(position);
        var upper = Math.Min(lower + 1, bands.Count - 1);
        var blend = position - lower;
        return bands[lower] * (1 - blend) + bands[upper] * blend;
    }
}
