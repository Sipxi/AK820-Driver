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
        var stillDark = effect.Render(TestFrames.Context(TestFrames.Audio([])));
        var recovered = pressed;
        for (var frame = 0; frame < 60; frame++)
        {
            recovered = effect.Render(TestFrames.Context(TestFrames.Audio([])));
        }

        Assert.Equal(RgbColor.Black, pressed[position]);
        Assert.Equal(RgbColor.Black, stillDark[position]);
        Assert.Equal(Orange, pressed[TestFrames.AnsiLayout.IndexOf("L")]);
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

    [Fact]
    public void Neighbours_dim_less_than_the_pressed_key()
    {
        var effect = new DarkOnPressEffect { Color = Orange };
        var layout = TestFrames.AnsiLayout;
        effect.Render(TestFrames.Context(TestFrames.Audio([])));

        effect.OnKeyPressed(layout.IndexOf("D"));
        var frame = effect.Render(TestFrames.Context(TestFrames.Audio([])));

        var pressed = frame[layout.IndexOf("D")];
        var neighbour = frame[layout.IndexOf("F")];
        var farAway = frame[layout.IndexOf("PgDn")];
        Assert.Equal(RgbColor.Black, pressed);
        Assert.InRange(neighbour.Red, 1, Orange.Red - 1);
        Assert.Equal(Orange, farAway);
    }
}
