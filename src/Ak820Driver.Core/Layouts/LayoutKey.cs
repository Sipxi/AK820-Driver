namespace Ak820Driver.Core.Layouts;

/// <summary>One lit key of a keyboard layout.</summary>
/// <param name="Name">Stable name from the driver config, e.g. "L-Shift".</param>
/// <param name="Label">Legend printed on the keycap, e.g. "Shift".</param>
/// <param name="LedIndex">The key's LED index in the firmware.</param>
/// <param name="Row">Row on the grid, 0 = function row.</param>
/// <param name="Column">Column on the grid, with the driver's offsets for wide keys applied.</param>
/// <param name="X">Left edge in key units (1 = one standard keycap).</param>
/// <param name="Y">Top edge in key units.</param>
/// <param name="Width">Width in key units.</param>
/// <param name="HidUsage">HID keyboard usage the key sends by default.</param>
public sealed record LayoutKey(string Name, string Label, int LedIndex, int Row, int Column, double X, double Y, double Width, int HidUsage)
{
    /// <summary>Horizontal center in key units.</summary>
    public double CenterX => X + Width / 2;

    /// <summary>Vertical center in key units.</summary>
    public double CenterY => Y + 0.5;
}
