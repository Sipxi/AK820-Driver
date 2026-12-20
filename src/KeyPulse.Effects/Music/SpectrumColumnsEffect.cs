using KeyPulse.Core.Layouts;
using KeyPulse.Core.Lighting;

namespace KeyPulse.Effects.Music;

/// <summary>
/// Spectrum analyzer across the board: each key column is a frequency band, bass on the left,
/// and the bar grows from the bottom row upward, low end of the palette at the bottom.
/// </summary>
public sealed class SpectrumColumnsEffect : IFrameEffect
{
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

        return keys.Select(key => ColorOf(key, BandValueForColumn(bands, key.Column, columnCount), rowCount, context.Colors)).ToArray();
    }

    private static RgbColor ColorOf(LayoutKey key, double bandValue, int rowCount, MusicPalette palette)
    {
        var rowFromBottom = rowCount - 1 - key.Row;
        var barHeight = bandValue * rowCount;
        var fill = Math.Clamp(barHeight - rowFromBottom, 0, 1);
        return palette.AtLevel((double)rowFromBottom / Math.Max(1, rowCount - 1)).Scale(fill);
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
