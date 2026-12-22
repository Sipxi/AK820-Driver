using Ak820Driver.Protocol.Macros;

namespace Ak820Driver.Protocol.Tests.Macros;

public sealed class MacroStorageCodecTests
{
    /// <summary>Macro 0 as read from the keyboard on 2026-12-22: press Q, W, E, then release them.</summary>
    private static readonly byte[] QweActions = Convert.FromHexString("550014B038001AB0140008B01E00143021001A3000000830");

    [Fact]
    public void The_stored_macro_decodes_to_press_q_w_e_then_release()
    {
        var steps = MacroStorageCodec.DecodeActions(QweActions);

        Assert.Equal(6, steps.Count);
        Assert.Equal(new MacroAction(MacroActionKind.Keyboard, 0x14, IsPress: true, 85), steps[0]);
        Assert.Equal(new MacroAction(MacroActionKind.Keyboard, 0x08, IsPress: false, 0), steps[5]);
    }

    [Fact]
    public void Encoding_the_stored_macro_gives_back_the_bytes_read_from_the_keyboard()
    {
        var macro = new Macro(0, MacroStorageCodec.DecodeActions(QweActions));

        var storage = MacroStorageCodec.Encode([macro]);

        Assert.Equal(Convert.FromHexString("90010000"), storage.Index[..4]);
        Assert.All(storage.Index[4..], value => Assert.Equal(0, value));
        Assert.Equal(Convert.FromHexString("0C000000").Concat(QweActions), storage.Blocks);
    }

    [Fact]
    public void Keyboard_steps_use_flags_b0_and_30_and_mouse_steps_90_and_10()
    {
        var bytes = new byte[4];

        new MacroAction(MacroActionKind.Keyboard, 0x0B, IsPress: true, 5).Encode(bytes);
        Assert.Equal(0xB0, bytes[3]);
        new MacroAction(MacroActionKind.Keyboard, 0x0B, IsPress: false, 5).Encode(bytes);
        Assert.Equal(0x30, bytes[3]);
        new MacroAction(MacroActionKind.Mouse, 0x01, IsPress: true, 5).Encode(bytes);
        Assert.Equal(0x90, bytes[3]);
        new MacroAction(MacroActionKind.Mouse, 0x01, IsPress: false, 5).Encode(bytes);
        Assert.Equal(0x10, bytes[3]);
    }

    [Fact]
    public void Blocks_are_packed_in_slot_order_and_empty_macros_are_left_out()
    {
        var press = new MacroAction(MacroActionKind.Keyboard, 0x04, IsPress: true, 10);
        Macro[] macros = [new(5, [press]), new(2, [press, press]), new(7, [])];

        var storage = MacroStorageCodec.Encode(macros);

        Assert.Equal(400u, BitConverter.ToUInt32(storage.Index, 2 * 4));
        Assert.Equal(412u, BitConverter.ToUInt32(storage.Index, 5 * 4));
        Assert.Equal(0u, BitConverter.ToUInt32(storage.Index, 7 * 4));
        Assert.Equal(12 + 8, storage.Blocks.Length);
    }

    [Fact]
    public void Macros_that_do_not_fit_are_refused()
    {
        var steps = Enumerable.Repeat(new MacroAction(MacroActionKind.Keyboard, 0x04, true, 10), 128).ToArray();

        Assert.Throws<ArgumentException>(() => MacroStorageCodec.Encode([new Macro(0, steps)]));
    }

    [Fact]
    public void Repeated_or_out_of_range_ids_are_refused()
    {
        Assert.Throws<ArgumentException>(() => MacroStorageCodec.Encode([new Macro(100, [])]));
        Assert.Throws<ArgumentException>(() => MacroStorageCodec.Encode([new Macro(1, []), new Macro(1, [])]));
    }
}
