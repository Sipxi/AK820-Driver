namespace KeyPulse.Protocol.Commands;

/// <summary>
/// Regions the official driver reads when it connects to an AK820, with its exact sizes
/// (docs/driver-excerpts/README.md, getters next to <c>GET_DEVICE_INFO</c>).
/// </summary>
public static class KeyboardMemoryRegions
{
    /// <summary>System settings: Win-key lock, sleep time, report rate and more.</summary>
    public static MemoryRegion GameMode { get; } = new("game-mode", Opcode.GetGameMode, 56);

    /// <summary>Active lighting effect.</summary>
    public static MemoryRegion LedEffect { get; } = new("led-effect", Opcode.GetLedEffect, LedEffectCodec.PayloadLength);

    /// <summary>Stored per-key colors: 128 × [ledId, r, g, b].</summary>
    public static MemoryRegion CustomLedData { get; } = new("custom-led-data", Opcode.GetCustomLedData, 512);

    /// <summary>Base layer key assignments: 128 × [pageType, param1, param2, param3].</summary>
    public static MemoryRegion KeyMatrix { get; } = new("key-matrix", Opcode.GetKey, 512);

    /// <summary>Fn layer key assignments, same layout as <see cref="KeyMatrix"/>.</summary>
    public static MemoryRegion FnKeyMatrix { get; } = new("fn-key-matrix", Opcode.GetFnKey, 512);

    /// <summary>Firmware default Fn layer. Some boards do not support it; the driver tolerates failure.</summary>
    public static MemoryRegion DefaultFnKeyMatrix { get; } = new("default-fn-key-matrix", Opcode.GetDefaultFnKeyMatrix, 512);

    /// <summary>Macro index: 100 little-endian u32 offsets into macro storage, 0 = empty slot.</summary>
    public static MemoryRegion MacroIndex { get; } = new("macro-index", Opcode.GetMacro, MacroStorage.IndexLength);

    /// <summary>Regions every backup must contain.</summary>
    public static IReadOnlyList<MemoryRegion> Required { get; } =
        [GameMode, LedEffect, CustomLedData, KeyMatrix, FnKeyMatrix, MacroIndex];
}
