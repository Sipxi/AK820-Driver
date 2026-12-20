namespace Ak820Driver.Protocol.Safety;

/// <summary>Thrown before writing a report that the active <see cref="OpcodeSafetyPolicy"/> refuses.</summary>
public sealed class UnsafePacketException : Exception
{
    /// <summary>Creates the exception with the policy's reason.</summary>
    /// <param name="message">Why the report was refused.</param>
    public UnsafePacketException(string message)
        : base(message)
    {
    }
}
