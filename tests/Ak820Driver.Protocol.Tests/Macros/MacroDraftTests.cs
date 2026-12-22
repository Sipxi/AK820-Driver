using Ak820Driver.Protocol.Macros;

namespace Ak820Driver.Protocol.Tests.Macros;

public sealed class MacroDraftTests
{
    private static readonly MacroAction PressA = new(MacroActionKind.Keyboard, 0x04, true, 20);
    private static readonly MacroAction ReleaseA = new(MacroActionKind.Keyboard, 0x04, false, 0);

    [Fact]
    public void A_new_macro_takes_the_lowest_free_slot()
    {
        var draft = new MacroDraft([new Macro(0, [PressA, ReleaseA])]);

        Assert.Equal(1, draft.Add());
        Assert.Equal(2, draft.Add());
    }

    [Fact]
    public void Steps_changes_and_removals_are_pending_until_accepted()
    {
        var draft = new MacroDraft([new Macro(0, [PressA, ReleaseA]), new Macro(3, [PressA, ReleaseA])]);

        draft.SetSteps(0, [PressA]);
        draft.Remove(3);

        Assert.Equal([0, 3], draft.ChangedIds);
        Assert.Single(draft.Macros);

        draft.Accept(draft.Macros);
        Assert.False(draft.HasChanges);
    }

    [Fact]
    public void Setting_the_same_steps_is_no_change()
    {
        var draft = new MacroDraft([new Macro(0, [PressA, ReleaseA])]);

        draft.SetSteps(0, [PressA, ReleaseA]);

        Assert.False(draft.HasChanges);
    }

    [Fact]
    public void Space_is_counted_and_an_oversized_draft_does_not_fit()
    {
        var draft = new MacroDraft([new Macro(0, [PressA, ReleaseA])]);
        Assert.Equal(12, draft.BytesUsed);

        draft.SetSteps(1, Enumerable.Repeat(PressA, 127).ToArray());

        Assert.False(draft.Fits);
    }

    [Fact]
    public void Discard_brings_back_the_stored_macros()
    {
        var draft = new MacroDraft([new Macro(0, [PressA, ReleaseA])]);
        draft.Remove(0);

        draft.Discard();

        Assert.False(draft.HasChanges);
        Assert.Single(draft.Macros);
    }
}
