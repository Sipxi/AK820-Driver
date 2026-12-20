namespace Ak820Driver.Protocol.Commands;

/// <summary>Which arrows a lighting mode's direction setting offers.</summary>
public enum DirectionAxis
{
    /// <summary>The mode has no direction.</summary>
    None,

    /// <summary>Left (1) and right (0).</summary>
    Horizontal,

    /// <summary>Up (2) and down (3).</summary>
    Vertical,
}

/// <summary>A built-in lighting mode of the keyboard firmware.</summary>
/// <param name="Id">Byte 0 of the LED effect.</param>
/// <param name="Name">English name (the driver only ships Chinese names; these are translations).</param>
/// <param name="UsesColor">The mode shows the chosen color (otherwise it picks its own colors).</param>
/// <param name="UsesSpeed">The mode is animated and has a speed.</param>
/// <param name="Axis">Direction arrows the mode offers.</param>
public sealed record LightingMode(byte Id, string Name, bool UsesColor, bool UsesSpeed, DirectionAxis Axis);
