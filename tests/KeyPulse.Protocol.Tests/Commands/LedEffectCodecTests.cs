using KeyPulse.Protocol.Commands;

namespace KeyPulse.Protocol.Tests.Commands;

public sealed class LedEffectCodecTests
{
    [Fact]
    public void Fields_are_read_from_their_documented_offsets()
    {
        byte[] payload = [0x0B, 0xFF, 0x80, 0x00, 0xFF, 0x01, 0x02, 0x03, 0x01, 0x05, 0x03, 0x02, 0x00, 0x00, 0xAA, 0x55];

        var effect = LedEffectCodec.Decode(payload);

        Assert.Equal(0x0B, effect.Mode);
        Assert.Equal((0xFF, 0x80, 0x00), (effect.Red, effect.Green, effect.Blue));
        Assert.Equal((0x01, 0x02, 0x03), (effect.SecondaryRed, effect.SecondaryGreen, effect.SecondaryBlue));
        Assert.Equal(1, effect.ColorMode);
        Assert.Equal(5, effect.Brightness);
        Assert.Equal(3, effect.Speed);
        Assert.Equal(2, effect.Direction);
        Assert.Equal((0xAA, 0x55), (effect.CheckCodeLow, effect.CheckCodeHigh));
    }

    [Fact]
    public void Short_payload_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => LedEffectCodec.Decode(new byte[15]));
    }
}
