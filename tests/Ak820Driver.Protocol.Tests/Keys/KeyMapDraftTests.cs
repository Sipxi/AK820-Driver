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
    public void Macros_can_be_put_on_keys_in_the_three_verified_modes()
    {
        var draft = NewDraft();

        draft.Set(KeyLayer.Fn, CapsSlot, KeyActionCatalog.Macro(1, MacroRepeat.Times, 3));
        draft.Set(KeyLayer.Fn, DelSlot, KeyActionCatalog.Macro(2, MacroRepeat.Toggle));

        Assert.Equal(new KeyAction(0x06, 1, 1, 3), draft.Current(KeyLayer.Fn, CapsSlot));
        Assert.Equal(new KeyAction(0x06, 2, 2, 0), draft.Current(KeyLayer.Fn, DelSlot));
    }

    [Fact]
    public void Unknown_macro_modes_are_refused()
    {
        Assert.Throws<ArgumentException>(() => NewDraft().Set(KeyLayer.Fn, CapsSlot, new KeyAction(0x06, 1, 3, 0)));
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
    public void Resetting_a_key_on_the_key_table_writes_the_default_page()
    {
        var draft = NewDraft();

        draft.ResetSlot(KeyLayer.Normal, CapsSlot);

        Assert.Equal(default, draft.Current(KeyLayer.Normal, CapsSlot));
    }

    [Fact]
    public void Resetting_a_key_on_the_fn_layer_brings_back_its_factory_action_even_outside_the_catalog()
    {
        var bluetooth1 = new KeyAction(0x0D, 0, 0, 2);
        var factory = KeyAction.WithSlot(new byte[KeyAction.TableLength], CapsSlot, bluetooth1);
        var draft = new KeyMapDraft(KeyTable(), new byte[KeyAction.TableLength], factory);

        draft.ResetSlot(KeyLayer.Fn, CapsSlot);

        Assert.Equal(bluetooth1, draft.Current(KeyLayer.Fn, CapsSlot));
    }

    [Fact]
    public void Resetting_fn_space_never_brings_back_factory_reset()
    {
        var factory = KeyAction.WithSlot(new byte[KeyAction.TableLength], SpaceSlot, FactoryReset);
        var fnLayer = KeyAction.WithSlot(new byte[KeyAction.TableLength], SpaceSlot, VolumeUp);
        var draft = new KeyMapDraft(KeyTable(), fnLayer, factory);

        draft.ResetSlot(KeyLayer.Fn, SpaceSlot);

        Assert.Equal(VolumeUp, draft.Current(KeyLayer.Fn, SpaceSlot));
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
