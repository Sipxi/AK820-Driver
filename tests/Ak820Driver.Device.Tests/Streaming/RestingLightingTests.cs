using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Streaming;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Tests.Streaming;

public sealed class RestingLightingTests
{
    private static readonly KeyboardLayout Layout = KnownLayouts.Ak820ProAnsi;

    [Fact]
    public void Static_mode_rests_on_its_color_at_its_brightness()
    {
        var effect = Effect(LightingModeCatalog.StaticModeId, brightness: 3) with { Red = 0xFF, Green = 0x80 };

        var frame = RestingLighting.FrameFor(effect, Layout);

        Assert.All(frame, color => Assert.Equal(new RgbColor(0x80, 0x40, 0x00), color));
    }

    [Fact]
    public void Per_key_mode_rests_on_each_key_color_in_layout_order()
    {
        var customColors = new RgbColor[CustomLedDataCodec.SlotCount];
        customColors[Layout.Keys[0].LedIndex] = new RgbColor(0xFF, 0, 0);

        var frame = RestingLighting.FrameFor(Effect(LightingModeCatalog.CustomModeId, brightness: 6), Layout, customColors);

        Assert.Equal(new RgbColor(0xFF, 0, 0), frame[0]);
        Assert.Equal(RgbColor.Black, frame[1]);
    }

    [Fact]
    public void Animated_modes_rest_on_black()
    {
        Assert.All(RestingLighting.FrameFor(Effect(7, brightness: 6), Layout), color => Assert.Equal(RgbColor.Black, color));
    }

    private static LedEffect Effect(byte mode, byte brightness) =>
        LedEffectCodec.Decode(new byte[LedEffectCodec.PayloadLength]) with { Mode = mode, Brightness = brightness };
}
