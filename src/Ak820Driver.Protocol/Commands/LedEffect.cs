namespace Ak820Driver.Protocol.Commands;

/// <summary>The 16-byte lighting effect (docs/RESEARCH_NOTES.md §6).</summary>
/// <param name="Mode">Effect mode ID.</param>
/// <param name="Red">Primary color, red.</param>
/// <param name="Green">Primary color, green.</param>
/// <param name="Blue">Primary color, blue.</param>
/// <param name="DriverSetting">Byte 4; the driver always writes 0xFF.</param>
/// <param name="SecondaryRed">Secondary color, red.</param>
/// <param name="SecondaryGreen">Secondary color, green.</param>
/// <param name="SecondaryBlue">Secondary color, blue.</param>
/// <param name="ColorMode">0 = single color, other values = multi-color variants.</param>
/// <param name="Brightness">Brightness as stored on the device.</param>
/// <param name="Speed">Animation speed as stored on the device.</param>
/// <param name="Direction">Animation direction.</param>
/// <param name="EffectModeType">Byte 12.</param>
/// <param name="CheckCodeLow">Byte 14; 0xAA when written by the driver.</param>
/// <param name="CheckCodeHigh">Byte 15; 0x55 when written by the driver.</param>
public sealed record LedEffect(
    byte Mode,
    byte Red,
    byte Green,
    byte Blue,
    byte DriverSetting,
    byte SecondaryRed,
    byte SecondaryGreen,
    byte SecondaryBlue,
    byte ColorMode,
    byte Brightness,
    byte Speed,
    byte Direction,
    byte EffectModeType,
    byte CheckCodeLow,
    byte CheckCodeHigh)
{
    /// <summary>
    /// The effect without the bytes the firmware does not echo back (driver setting and check code),
    /// so a written effect can be compared with the one read back.
    /// </summary>
    public LedEffect WithoutStorageMarkers() =>
        this with { DriverSetting = 0, CheckCodeLow = 0, CheckCodeHigh = 0 };
}
