using Ak820Driver.Protocol.Macros;

namespace Ak820Driver.Protocol.Tests.Macros;

public sealed class MacroEditingTests
{
    private static readonly MacroInput A = new(MacroActionKind.Keyboard, 0x04);
    private static readonly MacroInput Shift = new(MacroActionKind.Keyboard, 0xE1);
    private static readonly MacroInput LeftClick = new(MacroActionKind.Mouse, 1);

    [Fact]
    public void A_tap_goes_to_the_end_when_no_step_is_chosen()
    {
        var steps = MacroEditing.InsertTap([A.Press(10), A.Release(0)], null, LeftClick, 20);

        Assert.Equal([A.Press(10), A.Release(0), LeftClick.Press(20), LeftClick.Release(20)], steps);
    }

    [Fact]
    public void A_tap_goes_right_after_the_chosen_step()
    {
        var steps = MacroEditing.InsertTap([Shift.Press(5), Shift.Release(0)], 0, A, 20);

        Assert.Equal([Shift.Press(5), A.Press(20), A.Release(20), Shift.Release(0)], steps);
    }

    [Fact]
    public void Moving_swaps_neighbours_and_stops_at_the_ends()
    {
        MacroAction[] steps = [A.Press(1), A.Release(2), LeftClick.Press(3)];

        Assert.Equal([A.Release(2), A.Press(1), LeftClick.Press(3)], MacroEditing.Move(steps, 1, -1));
        Assert.Equal([A.Press(1), LeftClick.Press(3), A.Release(2)], MacroEditing.Move(steps, 1, 1));
        Assert.Equal(steps, MacroEditing.Move(steps, 0, -1));
        Assert.Equal(steps, MacroEditing.Move(steps, 2, 1));
    }

    [Fact]
    public void Inputs_without_a_later_release_are_held()
    {
        Assert.Empty(MacroEditing.HeldAtEnd([A.Press(1), A.Release(0)]));
        Assert.Equal([A], MacroEditing.HeldAtEnd([A.Release(0), A.Press(1)]));
        Assert.Equal([Shift, LeftClick], MacroEditing.HeldAtEnd([Shift.Press(1), A.Press(1), A.Release(1), LeftClick.Press(1)]));
    }

    [Fact]
    public void A_key_and_a_mouse_button_with_the_same_code_are_different()
    {
        var middleClick = new MacroInput(MacroActionKind.Mouse, 0x04);

        Assert.Equal([A], MacroEditing.HeldAtEnd([A.Press(1), middleClick.Release(0)]));
    }

    [Fact]
    public void Missing_releases_are_added_last_pressed_first()
    {
        var steps = MacroEditing.ReleaseHeld([Shift.Press(1), A.Press(1)]);

        Assert.Equal([Shift.Press(1), A.Press(1), A.Release(0), Shift.Release(0)], steps);
        Assert.Empty(MacroEditing.HeldAtEnd(steps));
    }

    [Fact]
    public void Mouse_steps_are_encoded_with_the_drivers_flags()
    {
        var bytes = new byte[8];
        LeftClick.Press(20).Encode(bytes);
        LeftClick.Release(0).Encode(bytes.AsSpan(4));

        Assert.Equal([20, 0, 1, 0x90, 0, 0, 1, 0x10], bytes);
        Assert.Equal(LeftClick.Press(20), MacroAction.Decode(bytes));
    }
}
