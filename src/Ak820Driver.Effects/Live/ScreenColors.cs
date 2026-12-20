using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Effects.Live;

/// <summary>Average screen colors on a coarse grid.</summary>
/// <param name="Columns">Grid width.</param>
/// <param name="Rows">Grid height.</param>
/// <param name="Cells">Colors row by row, starting at the top left.</param>
public sealed record ScreenColors(int Columns, int Rows, IReadOnlyList<RgbColor> Cells)
{
    /// <summary>The color at a relative position.</summary>
    /// <param name="x">0 = left edge, 1 = right edge.</param>
    /// <param name="y">0 = top edge, 1 = bottom edge.</param>
    /// <returns>The color of the cell there.</returns>
    public RgbColor At(double x, double y)
    {
        var column = Math.Clamp((int)(x * Columns), 0, Columns - 1);
        var row = Math.Clamp((int)(y * Rows), 0, Rows - 1);
        return Cells[row * Columns + column];
    }
}
