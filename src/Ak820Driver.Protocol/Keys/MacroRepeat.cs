namespace Ak820Driver.Protocol.Keys;

/// <summary>How a key runs its macro (param 2 of a macro slot), verified on 2026-12-22.</summary>
public enum MacroRepeat : byte
{
    /// <summary>Once per press; holding the key changes nothing.</summary>
    Once = 0,

    /// <summary>The number of times in param 3, per press.</summary>
    Times = 1,

    /// <summary>Starts repeating on a press and stops on the next press.</summary>
    Toggle = 2,
}
