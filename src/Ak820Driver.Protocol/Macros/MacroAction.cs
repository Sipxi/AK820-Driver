namespace Ak820Driver.Protocol.Macros;

/// <summary>What a macro step presses (bits 6–4 of its flags byte, RESEARCH_NOTES §13).</summary>
public enum MacroActionKind : byte
{
    /// <summary>A mouse button; the code is the button bit (1 left, 2 right, 4 middle, 8 back, 16 forward).</summary>
    Mouse = 1,

    /// <summary>Used by the driver for some text macros; written with the same flags as <see cref="Mouse"/>.</summary>
    Other = 2,

    /// <summary>A keyboard key; the code is the HID usage. Flags 0xB0 press, 0x30 release.</summary>
    Keyboard = 3,
}

/// <summary>One macro step: press or release something, then wait.</summary>
/// <param name="Kind">Keyboard or mouse.</param>
/// <param name="Code">HID usage of the key, or the mouse button bit.</param>
/// <param name="IsPress">True for press, false for release.</param>
/// <param name="DelayMilliseconds">Wait after this step, 0–65535 ms.</param>
public readonly record struct MacroAction(MacroActionKind Kind, byte Code, bool IsPress, int DelayMilliseconds)
{
    /// <summary>Bytes per step.</summary>
    public const int Length = 4;

    private const byte PressBit = 0x80;

    /// <summary>Decodes a step: delay (LE16), code, flags.</summary>
    /// <param name="bytes">Four bytes.</param>
    /// <returns>The step.</returns>
    public static MacroAction Decode(ReadOnlySpan<byte> bytes)
    {
        var flags = bytes[3];
        return new MacroAction((MacroActionKind)((flags >> 4) & 0x07), bytes[2], (flags & PressBit) != 0, bytes[0] | bytes[1] << 8);
    }

    /// <summary>
    /// Encodes the step as the driver does: keyboard steps get flags 0xB0/0x30, every other kind 0x90/0x10
    /// (writing a keyboard step with 0x90 would turn it into mouse clicks).
    /// </summary>
    /// <param name="destination">Four bytes.</param>
    public void Encode(Span<byte> destination)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(DelayMilliseconds);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(DelayMilliseconds, ushort.MaxValue);
        destination[0] = (byte)DelayMilliseconds;
        destination[1] = (byte)(DelayMilliseconds >> 8);
        destination[2] = Code;
        var kindBits = Kind == MacroActionKind.Keyboard ? (byte)0x30 : (byte)0x10;
        destination[3] = (byte)(kindBits | (IsPress ? PressBit : 0));
    }
}

/// <summary>A stored macro.</summary>
/// <param name="Id">Slot 0–99.</param>
/// <param name="Actions">The steps in order.</param>
public sealed record Macro(int Id, IReadOnlyList<MacroAction> Actions);
