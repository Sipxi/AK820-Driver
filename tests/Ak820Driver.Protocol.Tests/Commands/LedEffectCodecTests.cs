using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Protocol.Tests.Commands;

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

    [Fact]
    public void Encode_matches_the_official_driver_layout()
    {
        var effect = new LedEffect(
            Mode: 0x00, Red: 0xFF, Green: 0x4D, Blue: 0x00, DriverSetting: 0x00,
            SecondaryRed: 0x01, SecondaryGreen: 0x02, SecondaryBlue: 0x03, ColorMode: 0x01,
            Brightness: 6, Speed: 6, Direction: 2, EffectModeType: 0x04, CheckCodeLow: 0, CheckCodeHigh: 0);

        var payload = LedEffectCodec.Encode(effect);

        Assert.Equal(
            Convert.FromHexString("00FF4D00" + "FF010203" + "01060602" + "0400AA55"),
            payload);
    }

    [Fact]
    public void Encode_then_decode_keeps_every_visible_setting()
    {
        var effect = LedEffectCodec.Decode(Convert.FromHexString("0B102030" + "00000000" + "00020503" + "01000000"));

        var roundTripped = LedEffectCodec.Decode(LedEffectCodec.Encode(effect));

        Assert.Equal(effect.WithoutStorageMarkers(), roundTripped.WithoutStorageMarkers());
    }
}
