namespace Ak820Driver.Protocol.Safety;

/// <summary>
/// Opcodes that must never leave the host, whatever the allowlist says (CLAUDE.md, safety rules 1 and 2).
/// Source: docs/RESEARCH_NOTES.md §4.
/// </summary>
public static class ForbiddenOpcodes
{
    private const byte FactoryReset = 0x0F;
    private const byte FlashDownload = 0x4F;
    private const byte CalibrationFirst = 0x64;
    private const byte CalibrationLast = 0x6A;
    private const byte OtaFirst = 0x80;
    private const byte OtaLast = 0x88;

    /// <summary>Returns the reason an opcode is forbidden, or <c>null</c> if it is not.</summary>
    /// <param name="opcode">Raw opcode byte.</param>
    /// <returns>A human-readable reason, or <c>null</c>.</returns>
    public static string? GetReason(byte opcode) => opcode switch
    {
        FactoryReset => "SET_FACTORY_RESET would wipe the keyboard configuration",
        FlashDownload => "SET_FLASH_DOWNLOAD writes firmware flash",
        >= CalibrationFirst and <= CalibrationLast => "calibration / simulation test commands are off limits",
        >= OtaFirst and <= OtaLast => "OTA / boot / firmware / serial-number commands can brick the keyboard",
        _ => null,
    };

    /// <summary>True if the opcode must never be sent.</summary>
    /// <param name="opcode">Raw opcode byte.</param>
    /// <returns>Whether the opcode is forbidden.</returns>
    public static bool IsForbidden(byte opcode) => GetReason(opcode) is not null;
}
