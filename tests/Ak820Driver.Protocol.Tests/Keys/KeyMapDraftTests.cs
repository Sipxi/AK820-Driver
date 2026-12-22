using Ak820Driver.Protocol.Keys;

namespace Ak820Driver.Protocol.Tests.Keys;

public sealed class KeyMapDraftTests
{
    private const int CapsSlot = 48;
    private const int SpaceSlot = 83;
    private const int DelSlot = 106;

    private static readonly KeyAction FactoryReset = new(0x0D, 0, 0, 1);
    private static readonly KeyAction ShowGif = new(0x0D, 0, 0, 97);
    private static readonly KeyAction VolumeUp = KeyActionCatalog.Media.Single(choice => choice.Title == "Volume up").Action;

    [Fact]
    public void A_new_draft_has_no_changes()
    {
        Assert.False(NewDraft().HasChanges);
    }

    [Fact]
    public void Setting_a_slot_is_a_change_until_written()
    {
        var draft = NewDraft();

        draft.Set(KeyLayer.Normal, CapsSlot, KeyAction.Keyboard(0x29));

        var change = Assert.Single(draft.Changes);
        Assert.Equal(new KeyChange(KeyLayer.Normal, CapsSlot, KeyAction.Keyboard(0x39), KeyAction.Keyboard(0x29)), change);
        Assert.True(draft.HasChangesIn(KeyLayer.Normal));
        Assert.False(draft.HasChangesIn(KeyLayer.Fn));

        draft.Accept(KeyLayer.Normal, draft.PendingTable(KeyLayer.Normal));
        Assert.False(draft.HasChanges);
        Assert.Equal(KeyAction.Keyboard(0x29), draft.Stored(KeyLayer.Normal, CapsSlot));
    }

    [Fact]
    public void Setting_a_slot_back_to_what_is_stored_is_no_change()
    {
        var draft = NewDraft();
        draft.Set(KeyLayer.Normal, CapsSlot, KeyAction.Keyboard(0x29));

        draft.Set(KeyLayer.Normal, CapsSlot, KeyAction.Keyboard(0x39));

        Assert.False(draft.HasChanges);
    }

    [Fact]
    public void Factory_reset_cannot_be_set()
    {
        Assert.Throws<ArgumentException>(() => NewDraft().Set(KeyLayer.Fn, CapsSlot, FactoryReset));
    }

    [Fact]
    public void Connection_switching_functions_cannot_be_set()
    {
        var bluetooth1 = new KeyAction(0x0D, 0, 0, 2);

        Assert.Throws<ArgumentException>(() => NewDraft().Set(KeyLayer.Fn, CapsSlot, bluetooth1));
    }

    [Fact]
    public void Media_keys_and_vetted_functions_can_be_set()
    {
        var draft = NewDraft();

        draft.Set(KeyLayer.Fn, CapsSlot, VolumeUp);
        draft.Set(KeyLayer.Fn, DelSlot, ShowGif);

        Assert.Equal(2, draft.Changes.Count);
    }

    [Fact]
    public void Discard_drops_every_change()
    {
        var draft = NewDraft();
        draft.Set(KeyLayer.Fn, CapsSlot, VolumeUp);

        draft.Discard();

        Assert.False(draft.HasChanges);
    }

    [Fact]
    public void The_factory_fn_layer_comes_back_but_never_adds_factory_reset()
    {
        var fnLayer = new byte[KeyAction.TableLength];
        var factory = KeyAction.WithSlot(KeyAction.WithSlot(new byte[KeyAction.TableLength], SpaceSlot, FactoryReset), DelSlot, ShowGif);
        var draft = new KeyMapDraft(KeyTable(), fnLayer, factory);

        draft.ResetFnLayerToFactory();

        Assert.Equal(ShowGif, draft.Current(KeyLayer.Fn, DelSlot));
        Assert.Equal(default, draft.Current(KeyLayer.Fn, SpaceSlot));
    }

    [Fact]
    public void Factory_reset_already_on_the_keyboard_stays_with_the_factory_layer()
    {
        var withReset = KeyAction.WithSlot(new byte[KeyAction.TableLength], SpaceSlot, FactoryReset);
        var draft = new KeyMapDraft(KeyTable(), withReset, withReset);

        draft.ResetFnLayerToFactory();

        Assert.Equal(FactoryReset, draft.Current(KeyLayer.Fn, SpaceSlot));
        Assert.False(draft.HasChanges);
    }

    [Fact]
    public void Loading_a_backup_that_adds_factory_reset_is_refused()
    {
        var draft = NewDraft();
        var withReset = KeyAction.WithSlot(new byte[KeyAction.TableLength], SpaceSlot, FactoryReset);

        Assert.Throws<InvalidOperationException>(() => draft.LoadPending(KeyLayer.Fn, withReset));
    }

    [Fact]
    public void Every_offered_function_is_known_and_none_is_factory_reset_or_a_connection_switch()
    {
        int[] forbidden = [1, 2, 3, 4, 5, 31, 69, 70, 82, 49];

        Assert.All(KeyActionCatalog.Functions, choice => Assert.DoesNotContain(choice.Action.FunctionNumber, forbidden));
        Assert.All(KeyActionCatalog.Functions, choice => Assert.DoesNotMatch("^Function \\d+$", choice.Title));
    }

    private static KeyMapDraft NewDraft() => new(KeyTable(), new byte[KeyAction.TableLength], new byte[KeyAction.TableLength]);

    private static byte[] KeyTable() => KeyAction.WithSlot(new byte[KeyAction.TableLength], CapsSlot, KeyAction.Keyboard(0x39));
}
