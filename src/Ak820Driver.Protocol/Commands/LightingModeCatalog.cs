namespace Ak820Driver.Protocol.Commands;

/// <summary>
/// The lighting modes of the AK820 Pro: the official driver's default list (lighting chunk
/// <c>defalutLightingModeList</c>, see docs/driver-excerpts/README.md) plus "off". IDs 0 and 1 are
/// verified on the keyboard (docs/PROTOCOL_VERIFIED.md); the rest come from the driver. Mode 3
/// ("dark on press") is left out: it showed no effect on firmware 1.20. Mode 128 shows the per-key
/// colors stored with SET_CUSTOM_LED_DATA.
/// </summary>
public static class LightingModeCatalog
{
    /// <summary>Lighting off.</summary>
    public const byte OffModeId = 0x00;

    /// <summary>One color on every key.</summary>
    public const byte StaticModeId = 0x01;

    /// <summary>Per-key colors stored with SET_CUSTOM_LED_DATA.</summary>
    public const byte CustomModeId = 0x80;

    /// <summary>Color mode byte for a single chosen color.</summary>
    public const byte SingleColorMode = 0;

    /// <summary>Color mode byte for the rainbow (RGB) variant of a mode.</summary>
    public const byte RainbowColorMode = 1;

    /// <summary>Direction byte values as the driver's arrow buttons send them.</summary>
    public const byte DirectionRight = 0;

    /// <summary>Direction left.</summary>
    public const byte DirectionLeft = 1;

    /// <summary>Direction up.</summary>
    public const byte DirectionUp = 2;

    /// <summary>Direction down.</summary>
    public const byte DirectionDown = 3;

    /// <summary>Every selectable mode, in the driver's display order, starting with "Off".</summary>
    public static IReadOnlyList<LightingMode> Modes { get; } =
    [
        new(OffModeId, "Off", UsesColor: false, UsesSpeed: false, DirectionAxis.None),
        new(StaticModeId, "Static", UsesColor: true, UsesSpeed: false, DirectionAxis.None),
        new(2, "Light on press", UsesColor: true, UsesSpeed: true, DirectionAxis.None),
        new(4, "Starlight", UsesColor: true, UsesSpeed: true, DirectionAxis.None),
        new(5, "Snowfall", UsesColor: true, UsesSpeed: true, DirectionAxis.None),
        new(6, "Blossom", UsesColor: false, UsesSpeed: true, DirectionAxis.None),
        new(7, "Breathing", UsesColor: true, UsesSpeed: true, DirectionAxis.None),
        new(8, "Spectrum cycle", UsesColor: false, UsesSpeed: true, DirectionAxis.None),
        new(9, "Fountain", UsesColor: true, UsesSpeed: true, DirectionAxis.None),
        new(10, "Crossing lines", UsesColor: true, UsesSpeed: true, DirectionAxis.Vertical),
        new(11, "Wave", UsesColor: true, UsesSpeed: true, DirectionAxis.Horizontal),
        new(12, "Winding path", UsesColor: true, UsesSpeed: true, DirectionAxis.Horizontal),
        new(13, "Trigger", UsesColor: true, UsesSpeed: true, DirectionAxis.None),
        new(14, "Double hit", UsesColor: true, UsesSpeed: true, DirectionAxis.None),
        new(15, "Ripple", UsesColor: true, UsesSpeed: true, DirectionAxis.None),
        new(16, "Stream", UsesColor: true, UsesSpeed: true, DirectionAxis.Horizontal),
        new(17, "Layered peaks", UsesColor: true, UsesSpeed: true, DirectionAxis.None),
        new(18, "Slanting rain", UsesColor: true, UsesSpeed: true, DirectionAxis.Horizontal),
        new(19, "Shuttle", UsesColor: true, UsesSpeed: true, DirectionAxis.None),
        new(CustomModeId, "Per-key colors", UsesColor: false, UsesSpeed: false, DirectionAxis.None),
    ];

    /// <summary>Finds a mode by ID.</summary>
    /// <param name="id">Byte 0 of the LED effect.</param>
    /// <returns>The mode, or null for IDs this board does not offer.</returns>
    public static LightingMode? Find(byte id) => Modes.FirstOrDefault(mode => mode.Id == id);
}
