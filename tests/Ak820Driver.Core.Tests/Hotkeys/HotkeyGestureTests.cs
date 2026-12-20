using Ak820Driver.Core.Hotkeys;

namespace Ak820Driver.Core.Tests.Hotkeys;

public sealed class HotkeyGestureTests
{
    [Theory]
    [InlineData("Ctrl+Alt+Shift+M", HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, 0x4D)]
    [InlineData("Ctrl+Alt+Shift+Up", HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, 0x26)]
    [InlineData("Shift+Win+F12", HotkeyModifiers.Shift | HotkeyModifiers.Windows, 0x7B)]
    [InlineData("Ctrl+Shift+0", HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x30)]
    public void Text_and_key_codes_match_both_ways(string text, HotkeyModifiers modifiers, int virtualKey)
    {
        Assert.True(HotkeyGesture.TryParse(text, out var parsed));

        Assert.Equal(HotkeyGesture.TryCreate(modifiers, virtualKey), parsed);
        Assert.Equal(text, parsed.ToString());
    }

    [Fact]
    public void Case_spaces_and_modifier_order_do_not_matter()
    {
        Assert.True(HotkeyGesture.TryParse("shift + ALT + ctrl + m", out var parsed));

        Assert.Equal("Ctrl+Alt+Shift+M", parsed.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("M")]
    [InlineData("Ctrl+C")]
    [InlineData("Ctrl+Ctrl+C")]
    [InlineData("Ctrl+Alt")]
    [InlineData("Ctrl+Alt+")]
    [InlineData("Ctrl+Alt+Nothing")]
    [InlineData("Hyper+Ctrl+Alt+M")]
    public void Unsafe_or_unknown_combinations_are_rejected(string? text)
    {
        Assert.False(HotkeyGesture.TryParse(text, out _));
    }
}
