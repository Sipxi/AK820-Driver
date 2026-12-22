namespace Ak820Driver.Protocol.Keys;

/// <summary>First byte of a key slot: what kind of action it holds (driver table <c>LA</c>, RESEARCH_NOTES §13).</summary>
public enum KeyActionPage : byte
{
    /// <summary>No assignment: the key does what the firmware does by default.</summary>
    Default = 0,

    /// <summary>Mouse button or wheel; param 1 is 1 for a button, 3 for the wheel.</summary>
    Mouse = 1,

    /// <summary>A keyboard key: param 1 modifier bits, param 2 HID usage.</summary>
    Keyboard = 2,

    /// <summary>A media key: 16-bit consumer usage in params 1 (low) and 2 (high).</summary>
    ConsumerKey = 3,

    /// <summary>System key.</summary>
    SystemKey = 4,

    /// <summary>Extra function.</summary>
    ExtraFunction = 5,

    /// <summary>Macro; params carry the macro number and how it repeats.</summary>
    Macro = 6,

    /// <summary>Combination.</summary>
    Combination = 7,

    /// <summary>Dynamic keystroke (magnetic boards).</summary>
    DynamicKeystroke = 8,

    /// <summary>Mod-tap.</summary>
    ModTap = 9,

    /// <summary>Toggle.</summary>
    Toggle = 10,

    /// <summary>SOCD (magnetic boards).</summary>
    Socd = 11,

    /// <summary>Rapid snap (magnetic boards).</summary>
    RapidSnap = 12,

    /// <summary>A firmware function; its 24-bit number is in params 1–3, high byte first.</summary>
    Function = 13,

    /// <summary>End.</summary>
    End = 14,

    /// <summary>Multi-point travel (magnetic boards).</summary>
    MultiPointTravel = 15,

    /// <summary>Gamepad.</summary>
    Gamepad = 16,
}
