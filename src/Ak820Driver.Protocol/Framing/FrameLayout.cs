namespace Ak820Driver.Protocol.Framing;

/// <summary>Byte layout of the AA/55 request and response frames (docs/RESEARCH_NOTES.md §3).</summary>
public static class FrameLayout
{
    /// <summary>Byte 0 of every request frame.</summary>
    public const byte RequestMagic = 0xAA;

    /// <summary>Byte 0 of every response frame.</summary>
    public const byte ResponseMagic = 0x55;

    /// <summary>Length of the standard header; the payload starts at this offset.</summary>
    public const int HeaderLength = 8;

    internal const int MagicOffset = 0;
    internal const int OpcodeOffset = 1;
    internal const int LengthOffset = 2;
    internal const int AddressLowOffset = 3;
    internal const int AddressHighOffset = 4;
    internal const int HeaderParameterOffset = 5;
    internal const int LastPacketFlagOffset = 6;
}
