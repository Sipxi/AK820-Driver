using Ak820Driver.Protocol.Macros;

namespace Ak820Driver.Protocol.Tests.Macros;

public sealed class MacroRecorderTests
{
    private const byte H = 0x0B;
    private const byte I = 0x0C;
    private const byte LeftCtrl = 0xE0;

    private static TimeSpan Ms(int value) => TimeSpan.FromMilliseconds(value);

    [Fact]
    public void Each_step_waits_until_the_next_event_and_the_last_waits_zero()
    {
        var recorder = new MacroRecorder();
        recorder.Press(H, Ms(0));
        recorder.Release(H, Ms(80));
        recorder.Press(I, Ms(130));
        recorder.Release(I, Ms(200));

        var steps = recorder.Finish();

        Assert.Equal(
            [
                new MacroAction(MacroActionKind.Keyboard, H, true, 80),
                new MacroAction(MacroActionKind.Keyboard, H, false, 50),
                new MacroAction(MacroActionKind.Keyboard, I, true, 70),
                new MacroAction(MacroActionKind.Keyboard, I, false, 0),
            ],
            steps);
    }

    [Fact]
    public void Auto_repeat_presses_of_a_held_key_are_dropped()
    {
        var recorder = new MacroRecorder();
        recorder.Press(H, Ms(0));
        recorder.Press(H, Ms(500));
        recorder.Press(H, Ms(530));
        recorder.Release(H, Ms(600));

        Assert.Equal(2, recorder.Finish().Count);
    }

    [Fact]
    public void A_release_of_a_key_pressed_before_recording_is_dropped()
    {
        var recorder = new MacroRecorder();
        recorder.Release(LeftCtrl, Ms(0));

        Assert.Empty(recorder.Finish());
    }

    [Fact]
    public void Keys_still_down_at_the_end_are_released_so_nothing_sticks()
    {
        var recorder = new MacroRecorder();
        recorder.Press(LeftCtrl, Ms(0));
        recorder.Press(H, Ms(40));

        var steps = recorder.Finish();

        Assert.Equal(4, steps.Count);
        Assert.All(steps.Skip(2), step => Assert.False(step.IsPress));
        Assert.Equal([H, LeftCtrl], steps.Skip(2).Select(step => step.Code));
    }
}
