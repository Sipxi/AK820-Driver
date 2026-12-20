namespace Ak820Driver.Protocol;

/// <summary>
/// Command opcodes of the main protocol module (byte 1 of a request frame).
/// Source: docs/RESEARCH_NOTES.md §4 ([JS], unverified). Hall-effect-only and calibration
/// opcodes are left out on purpose. OTA, flash download, factory reset and calibration live in
/// <see cref="Safety.ForbiddenOpcodes"/> instead, so they can never be referenced by name.
/// </summary>
public enum Opcode : byte
{
    /// <summary>0x01. Purpose unclear; maybe wraps writes (RESEARCH_NOTES §3).</summary>
    CommunicationStart = 0x01,

    /// <summary>0x02. Counterpart of <see cref="CommunicationStart"/>.</summary>
    CommunicationEnd = 0x02,

    /// <summary>0x10. Device info, 48-byte payload (RESEARCH_NOTES §5).</summary>
    GetDeviceInfo = 0x10,

    /// <summary>0x11. Game mode state, 56 bytes.</summary>
    GetGameMode = 0x11,

    /// <summary>0x12. Key matrix.</summary>
    GetKey = 0x12,

    /// <summary>0x13. Current LED effect.</summary>
    GetLedEffect = 0x13,

    /// <summary>0x14. Custom LED data, 512 bytes = 128 × [ledId, r, g, b].</summary>
    GetCustomLedData = 0x14,

    /// <summary>0x15. Macros.</summary>
    GetMacro = 0x15,

    /// <summary>0x16. Fn layer.</summary>
    GetFnKey = 0x16,

    /// <summary>0x1B. Light box.</summary>
    GetLightBox = 0x1B,

    /// <summary>0x1C. Default Fn key matrix.</summary>
    GetDefaultFnKeyMatrix = 0x1C,

    /// <summary>0x1D. Side light.</summary>
    GetSideLight = 0x1D,

    /// <summary>0x1E. Trigger key.</summary>
    GetTriggerKey = 0x1E,

    /// <summary>0x1F. Default key matrix.</summary>
    GetDefaultKeyMatrix = 0x1F,

    /// <summary>0x21. Persistent setting.</summary>
    SetGameMode = 0x21,

    /// <summary>0x22. Key remap. Needs backup and explicit user OK.</summary>
    SetKey = 0x22,

    /// <summary>0x23. LED effect, 16-byte payload (RESEARCH_NOTES §6).</summary>
    SetLedEffect = 0x23,

    /// <summary>0x24. Custom LED data. Probably persistent: never stream through it.</summary>
    SetCustomLedData = 0x24,

    /// <summary>0x25. Macros. Needs backup and explicit user OK.</summary>
    SetMacro = 0x25,

    /// <summary>0x26. Fn layer. Needs backup and explicit user OK.</summary>
    SetFnKey = 0x26,

    /// <summary>0x2A. Dot matrix mode.</summary>
    SetDotMatrixMode = 0x2A,

    /// <summary>0x2B. Light box.</summary>
    SetLightBox = 0x2B,

    /// <summary>0x2D. Side light.</summary>
    SetSideLight = 0x2D,

    /// <summary>0x2E. Trigger key.</summary>
    SetTriggerKey = 0x2E,

    /// <summary>0x30. Custom function on.</summary>
    SetKeyboardCustomFunctionOn = 0x30,

    /// <summary>0x31. Custom function off.</summary>
    SetKeyboardCustomFunctionOff = 0x31,

    /// <summary>0x32. Despite the name, used by music V2 over USB to STREAM per-key RGB (RESEARCH_NOTES §7.4).</summary>
    GetLedData = 0x32,

    /// <summary>0x33. Sends 128 × [ledId, 0, 0, 0] and gets current colors back. Side effects unknown.</summary>
    GetAllLightsRgb = 0x33,

    /// <summary>0x34. Screen clock, see <see cref="Commands.SetScreenClockCommand"/>. Not a live-frame channel.</summary>
    SetTemporaryCommandData = 0x34,

    /// <summary>0x35. Music V1 21-band packet / generic wireless music (RESEARCH_NOTES §7.3).</summary>
    SetMusicData = 0x35,

    /// <summary>0x36. Clear LED data.</summary>
    ClearLedData = 0x36,

    /// <summary>0x37. All-lights RGB over 2.4G.</summary>
    GetAllLightsRgb24G = 0x37,

    /// <summary>0x3B. All-lights RGB over 2.4G, 64-byte reports.</summary>
    GetAllLightsRgb24G64Byte = 0x3B,

    /// <summary>0x3C. 2.4G 64-byte RGB565 music stream (RESEARCH_NOTES §7.4).</summary>
    SetMusicData24G64Byte = 0x3C,

    /// <summary>0x3D. Dot matrix config.</summary>
    GetDotMatrixConfig = 0x3D,

    /// <summary>0x40. TFT material list.</summary>
    GetMaterialList = 0x40,

    /// <summary>0x41. LED user animation.</summary>
    SetLedUserAnimation = 0x41,

    /// <summary>0x42. LED data. Candidate for live frames; persistence unknown.</summary>
    SetLedData = 0x42,

    /// <summary>0x43. TFT material info.</summary>
    GetMaterialInfo = 0x43,

    /// <summary>0x4D. TFT material.</summary>
    SetTftMaterial = 0x4D,

    /// <summary>0x50. TFT GIF upload.</summary>
    SetTftUserAnimation = 0x50,

    /// <summary>0x51. TFT built-in preset.</summary>
    SetTftBuiltInIndex = 0x51,

    /// <summary>0x52. TFT screen page.</summary>
    SetTftScreenPage = 0x52,

    /// <summary>0x90. Active profile.</summary>
    SetProfile = 0x90,
}
