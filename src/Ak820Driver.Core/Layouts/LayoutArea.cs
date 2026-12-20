namespace Ak820Driver.Core.Layouts;

/// <summary>A rectangle on the board in key units.</summary>
/// <param name="X">Left edge.</param>
/// <param name="Y">Top edge.</param>
/// <param name="Width">Width.</param>
/// <param name="Height">Height.</param>
public sealed record LayoutArea(double X, double Y, double Width, double Height);
