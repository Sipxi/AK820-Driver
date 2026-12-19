namespace KeyPulse.Core.Layouts;

/// <summary>One lit key of a keyboard layout.</summary>
/// <param name="Name">Label as printed on the keycap.</param>
/// <param name="LedIndex">The key's LED index in the firmware.</param>
/// <param name="Row">Row on the grid, 0 = function row.</param>
/// <param name="Column">Column on the grid, with the driver's offsets for wide keys applied.</param>
/// <param name="HidUsage">HID keyboard usage the key sends by default.</param>
public sealed record LayoutKey(string Name, int LedIndex, int Row, int Column, int HidUsage);
