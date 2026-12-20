using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Effects.Music;

/// <summary>
/// Spectrum analyzer across the board: each key column is a frequency band, bass on the left,
/// and the bar grows from the bottom row upward, low end of the palette at the bottom. The brighter
/// the background, the deeper and darker the bar tones, so the bars stay readable over it.
/// </summary>
public sealed class SpectrumColumnsEffect : IFrameEffect, IDrawsOwnBackground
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

        return keys.Select(key => ColorOf(key, BandValueForColumn(bands, key.Column, columnCount), rowCount, context)).ToArray();
    }

    private static RgbColor ColorOf(LayoutKey key, double bandValue, int rowCount, EffectFrameContext context)
    {
        var rowFromBottom = rowCount - 1 - key.Row;
        var barHeight = bandValue * rowCount;
        var fill = Math.Clamp(barHeight - rowFromBottom, 0, 1);
        var heightShare = (double)rowFromBottom / Math.Max(1, rowCount - 1);
        return context.OverBackground(context.ToneAtLevel(heightShare), fill);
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
