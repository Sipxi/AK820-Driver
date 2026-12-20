using KeyPulse.Core.Lighting;
using KeyPulse.Effects.Typing;

namespace KeyPulse.Effects.Tests.Typing;

public sealed class DarkOnPressEffectTests
{
    private static readonly RgbColor Orange = new(0xFF, 0x4D, 0x00);

    [Fact]
    public void Idle_board_glows_in_the_chosen_color()
    {
        var effect = new DarkOnPressEffect { Color = Orange };

        var frame = effect.Render(TestFrames.Context(TestFrames.Audio([])));

        Assert.All(frame, color => Assert.Equal(Orange, color));
    }

    [Fact]
    public void Pressed_key_goes_dark_and_fades_back()
    {
        var effect = new DarkOnPressEffect { Color = Orange };
        var position = TestFrames.AnsiLayout.IndexOf("A");
        effect.Render(TestFrames.Context(TestFrames.Audio([])));

        effect.OnKeyPressed(position);
        var pressed = effect.Render(TestFrames.Context(TestFrames.Audio([])));
        var recovered = pressed;
        for (var frame = 0; frame < 30; frame++)
        {
            recovered = effect.Render(TestFrames.Context(TestFrames.Audio([])));
        }

        Assert.Equal(RgbColor.Black, pressed[position]);
        Assert.Equal(Orange, pressed[TestFrames.AnsiLayout.IndexOf("S")]);
        Assert.Equal(Orange, recovered[position]);
    }

    [Fact]
    public void Presses_outside_the_board_are_ignored()
    {
        var effect = new DarkOnPressEffect { Color = Orange };

        effect.OnKeyPressed(-1);
        effect.OnKeyPressed(500);

        Assert.All(effect.Render(TestFrames.Context(TestFrames.Audio([]))), color => Assert.Equal(Orange, color));
    }
}
