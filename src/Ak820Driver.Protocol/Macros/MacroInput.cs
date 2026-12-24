namespace Ak820Driver.Protocol.Macros;

/// <summary>What a step presses or releases.</summary>
/// <param name="Kind">Keyboard or mouse.</param>
/// <param name="Code">HID usage of the key, or the mouse button bit.</param>
public readonly record struct MacroInput(MacroActionKind Kind, byte Code)
{
    /// <summary>A press step.</summary>
    /// <param name="delayMilliseconds">Wait after it.</param>
    /// <returns>The step.</returns>
    public MacroAction Press(int delayMilliseconds) => new(Kind, Code, true, delayMilliseconds);

    /// <summary>A release step.</summary>
    /// <param name="delayMilliseconds">Wait after it.</param>
    /// <returns>The step.</returns>
    public MacroAction Release(int delayMilliseconds) => new(Kind, Code, false, delayMilliseconds);
}
