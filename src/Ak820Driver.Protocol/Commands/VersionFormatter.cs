namespace Ak820Driver.Protocol.Commands;

/// <summary>Formats a 16-bit version the way the official driver does: high byte, dot, low byte as hex digits.</summary>
public static class VersionFormatter
{
    /// <summary>Formats a raw version, e.g. 0x0107 as "1.07".</summary>
    /// <param name="rawVersion">The raw 16-bit version.</param>
    /// <returns>The formatted version.</returns>
    public static string Format(ushort rawVersion) => $"{rawVersion >> 8:X}.{rawVersion & 0xFF:X2}";
}
