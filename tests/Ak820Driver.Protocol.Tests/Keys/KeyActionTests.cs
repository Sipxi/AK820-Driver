using Ak820Driver.Protocol.Keys;

namespace Ak820Driver.Protocol.Tests.Keys;

public sealed class KeyActionTests
{
    private static string? Names(int usage) => usage switch
    {
        0x29 => "Esc",
        0x06 => "C",
        _ => null,
    };

    [Fact]
    public void A_table_has_128_slots_of_four_bytes()
    {
        var table = new byte[KeyAction.TableLength];
        table[0] = 0x02;
        table[2] = 0x29;
        table[127 * 4] = 0x0D;
        table[127 * 4 + 3] = 0x4B;

        var actions = KeyAction.ParseTable(table);

        Assert.Equal(128, actions.Length);
        Assert.Equal(new KeyAction(0x02, 0, 0x29, 0), actions[0]);
        Assert.Equal(75, actions[127].FunctionNumber);
    }

    [Fact]
    public void A_short_table_is_refused()
    {
        Assert.Throws<ArgumentException>(() => KeyAction.ParseTable(new byte[100]));
    }

    [Theory]
    [InlineData(0x00, 0x00, 0x00, 0x00, "(default)")]
    [InlineData(0x02, 0x00, 0x29, 0x00, "Esc")]
    [InlineData(0x02, 0x01, 0x06, 0x00, "L-Ctrl+C")]
    [InlineData(0x02, 0x10, 0x00, 0x00, "R-Ctrl")]
    [InlineData(0x02, 0x00, 0xE1, 0x00, "L-Shift")]
    [InlineData(0x02, 0x00, 0x68, 0x00, "HID 0x68")]
    [InlineData(0x03, 0xE9, 0x00, 0x00, "Volume up")]
    [InlineData(0x03, 0x23, 0x02, 0x00, "Browser home")]
    [InlineData(0x01, 0x01, 0x10, 0x00, "Mouse forward")]
    [InlineData(0x01, 0x03, 0xFF, 0x00, "Wheel down")]
    [InlineData(0x0D, 0x00, 0x00, 0x4B, "Function 75: Open driver")]
    [InlineData(0x0D, 0x00, 0x00, 0x01, "Function 1: Factory reset")]
    [InlineData(0x06, 0x03, 0x00, 0x00, "Macro 3")]
    [InlineData(0x06, 0x03, 0x01, 0x05, "Macro 3 ×5")]
    [InlineData(0x06, 0x03, 0x02, 0x00, "Macro 3, toggle")]
    [InlineData(0x81, 0x02, 0x00, 0x05, "Function (new format) 81 02 00 05")]
    [InlineData(0x30, 0x00, 0x00, 0x00, "Unknown 30 00 00 00")]
    public void Actions_are_described_by_name(byte page, byte param1, byte param2, byte param3, string expected)
    {
        Assert.Equal(expected, KeyActionNames.Describe(new KeyAction(page, param1, param2, param3), Names));
    }
}

public sealed class HidUsageNamesTests
{
    [Theory]
    [InlineData(0x46, "PrtSc")]
    [InlineData(0x48, "Pause")]
    [InlineData(0x59, "Num 1")]
    [InlineData(0x61, "Num 9")]
    [InlineData(0x62, "Num 0")]
    [InlineData(0x68, "F13")]
    [InlineData(0x73, "F24")]
    public void Usages_without_a_key_on_the_board_have_names(int usage, string expected)
    {
        Assert.Equal(expected, HidUsageNames.Find(usage));
    }

    [Fact]
    public void Unknown_usages_have_no_name()
    {
        Assert.Null(HidUsageNames.Find(0x04));
    }
}

public sealed class KeyTableEditTests
{
    [Fact]
    public void Replacing_a_slot_changes_only_its_four_bytes()
    {
        var table = Enumerable.Range(0, KeyAction.TableLength).Select(index => (byte)index).ToArray();

        var edited = KeyAction.WithSlot(table, 48, KeyAction.Keyboard(0x29));

        Assert.Equal(new byte[] { 0x02, 0x00, 0x29, 0x00 }, edited[192..196]);
        Assert.Equal(table[..192], edited[..192]);
        Assert.Equal(table[196..], edited[196..]);
        Assert.Equal((byte)192, table[192]);
    }

    [Fact]
    public void A_slot_outside_the_table_is_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => KeyAction.WithSlot(new byte[KeyAction.TableLength], 128, KeyAction.Keyboard(0x29)));
    }

    [Fact]
    public void A_keyboard_action_carries_usage_and_modifiers()
    {
        Assert.Equal(new KeyAction(0x02, 0x01, 0x06, 0x00), KeyAction.Keyboard(0x06, modifiers: 0x01));
    }
}
