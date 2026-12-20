using Ak820Driver.Core.Input;
using Ak820Driver.Core.Layouts;

namespace Ak820Driver.Core.Tests.Input;

public sealed class VirtualKeyMapTests
{
    [Theory]
    [InlineData(0x41, "A")]
    [InlineData(0x5A, "Z")]
    [InlineData(0x31, "1 !")]
    [InlineData(0x30, "0 )")]
    [InlineData(0x1B, "Esc")]
    [InlineData(0x7B, "F12")]
    [InlineData(0x2E, "Del")]
    [InlineData(0xA0, "L-Shift")]
    [InlineData(0xA1, "R-Shift")]
    [InlineData(0x26, "↑")]
    [InlineData(0x20, "Spacebar")]
    public void Virtual_keys_find_their_key_on_the_board(int virtualKey, string keyName)
    {
        var layout = KnownLayouts.Ak820ProAnsi;

        Assert.True(VirtualKeyMap.TryGetHidUsage(virtualKey, out var hidUsage));
        Assert.Equal(layout.IndexOf(keyName), layout.IndexOfHidUsage(hidUsage));
    }

    [Fact]
    public void Every_key_except_fn_is_reachable_from_a_virtual_key()
    {
        var layout = KnownLayouts.Ak820ProAnsi;
        var reachable = Enumerable.Range(0, 256)
            .Select(virtualKey => VirtualKeyMap.TryGetHidUsage(virtualKey, out var hidUsage) ? layout.IndexOfHidUsage(hidUsage) : -1)
            .Where(position => position >= 0)
            .ToHashSet();

        var unreachable = layout.Keys.Where((_, position) => !reachable.Contains(position)).Select(key => key.Name);

        Assert.Equal(["Fn"], unreachable);
    }

    [Fact]
    public void Numpad_keys_are_not_mapped()
    {
        Assert.False(VirtualKeyMap.TryGetHidUsage(0x60, out _));
    }
}
