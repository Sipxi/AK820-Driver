namespace Ak820Driver.Protocol.Safety;

/// <summary>Opcode allowlists per development phase. Grow these only after a command is understood.</summary>
public static class OpcodeAllowlists
{
    /// <summary>Phase 0: nothing may be sent.</summary>
    public static IReadOnlySet<Opcode> Nothing { get; } = new HashSet<Opcode>();

    /// <summary>Phase 1, first hardware contact: only <see cref="Opcode.GetDeviceInfo"/>.</summary>
    public static IReadOnlySet<Opcode> DeviceInfoOnly { get; } = new HashSet<Opcode> { Opcode.GetDeviceInfo };

    /// <summary>Queries used to back up the keyboard state, exactly those the official driver sends on connect.</summary>
    public static IReadOnlySet<Opcode> BackupQueries { get; } = new HashSet<Opcode>
    {
        Opcode.GetDeviceInfo,
        Opcode.GetGameMode,
        Opcode.GetLedEffect,
        Opcode.GetCustomLedData,
        Opcode.GetKey,
        Opcode.GetFnKey,
        Opcode.GetDefaultFnKeyMatrix,
        Opcode.GetMacro,
    };

    /// <summary>
    /// Phase 2, first write: the backup queries plus <see cref="Opcode.SetLedEffect"/>, which changes only
    /// the lighting effect and can be restored from a backup.
    /// </summary>
    public static IReadOnlySet<Opcode> LedEffectWrite { get; } = new HashSet<Opcode>(BackupQueries) { Opcode.SetLedEffect };

    /// <summary>
    /// Key table write: the backup queries plus <see cref="Opcode.SetKey"/>. The Fn layer and macros
    /// stay out of reach.
    /// </summary>
    public static IReadOnlySet<Opcode> KeyTableWrite { get; } = new HashSet<Opcode>(BackupQueries) { Opcode.SetKey };

    /// <summary>Fn layer write: the backup queries plus <see cref="Opcode.SetFnKey"/>. The key table and macros stay out of reach.</summary>
    public static IReadOnlySet<Opcode> FnLayerWrite { get; } = new HashSet<Opcode>(BackupQueries) { Opcode.SetFnKey };

    /// <summary>Macro write: the backup queries plus <see cref="Opcode.SetMacro"/>. Keys and the Fn layer stay out of reach.</summary>
    public static IReadOnlySet<Opcode> MacroWrite { get; } = new HashSet<Opcode>(BackupQueries) { Opcode.SetMacro };

    /// <summary>Screen picture upload on the wired 0xFF67 collection: only the upload opcode.</summary>
    public static IReadOnlySet<Opcode> ScreenUpload { get; } = new HashSet<Opcode> { Opcode.SetTftUserAnimation };

    /// <summary>Screen page switch: only the command that picks the page.</summary>
    public static IReadOnlySet<Opcode> ScreenPageWrite { get; } = new HashSet<Opcode> { Opcode.SetTftScreenPage };

    /// <summary>Screen clock and system info: only the temporary data command that carries them.</summary>
    public static IReadOnlySet<Opcode> ScreenClockWrite { get; } = new HashSet<Opcode> { Opcode.SetTemporaryCommandData };

    /// <summary>
    /// Live frames: device info, the stored effect (to fade back to it) and the 2.4G per-key stream.
    /// Nothing that writes settings.
    /// </summary>
    public static IReadOnlySet<Opcode> LiveFrameStream { get; } = new HashSet<Opcode>
    {
        Opcode.GetDeviceInfo,
        Opcode.GetLedEffect,
        Opcode.SetMusicData24G64Byte,
    };

    /// <summary>
    /// Live frames over the USB cable: device info, the stored effect and the per-key stream
    /// <see cref="Opcode.GetLedData"/>. Nothing that writes settings.
    /// </summary>
    public static IReadOnlySet<Opcode> WiredLiveFrameStream { get; } = new HashSet<Opcode>
    {
        Opcode.GetDeviceInfo,
        Opcode.GetLedEffect,
        Opcode.GetLedData,
    };

    /// <summary>
    /// The desktop app: everything needed to back up, change the stored LED effect and per-key colors,
    /// stream live frames, set the screen clock, and write the key table, the Fn layer and the macros (only
    /// after the user confirms; key tables through the factory-reset check of <see cref="Keys.KeyTableWrite"/>).
    /// </summary>
    public static IReadOnlySet<Opcode> DesktopApp { get; } = new HashSet<Opcode>(BackupQueries)
    {
        Opcode.SetLedEffect, Opcode.SetCustomLedData, Opcode.SetMusicData24G64Byte, Opcode.SetTemporaryCommandData,
        Opcode.SetKey, Opcode.SetFnKey, Opcode.SetMacro,
    };

    /// <summary>
    /// The desktop app over the USB cable: the same as <see cref="DesktopApp"/>, with the cable's live
    /// stream <see cref="Opcode.GetLedData"/> in place of the 2.4G one.
    /// </summary>
    public static IReadOnlySet<Opcode> DesktopAppWired { get; } = new HashSet<Opcode>(BackupQueries)
    {
        Opcode.SetLedEffect, Opcode.SetCustomLedData, Opcode.GetLedData, Opcode.SetTemporaryCommandData,
        Opcode.SetKey, Opcode.SetFnKey, Opcode.SetMacro,
    };

    /// <summary>
    /// Phase 1: plain queries only. Deliberately excludes <see cref="Opcode.GetLedData"/> (it streams
    /// colors) and the <c>GetAllLightsRgb*</c> family (their request carries LED data; side effects unknown).
    /// </summary>
    public static IReadOnlySet<Opcode> ReadOnlyQueries { get; } = new HashSet<Opcode>
    {
        Opcode.GetDeviceInfo,
        Opcode.GetGameMode,
        Opcode.GetKey,
        Opcode.GetLedEffect,
        Opcode.GetCustomLedData,
        Opcode.GetMacro,
        Opcode.GetFnKey,
        Opcode.GetLightBox,
        Opcode.GetDefaultFnKeyMatrix,
        Opcode.GetSideLight,
        Opcode.GetTriggerKey,
        Opcode.GetDefaultKeyMatrix,
        Opcode.GetDotMatrixConfig,
        Opcode.GetMaterialList,
        Opcode.GetMaterialInfo,
    };
}
