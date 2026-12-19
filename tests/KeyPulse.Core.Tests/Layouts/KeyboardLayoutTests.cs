using KeyPulse.Core.Layouts;

namespace KeyPulse.Core.Tests.Layouts;

public sealed class KeyboardLayoutTests
{
    private static readonly string AnsiLayoutPath = Path.Combine(AppContext.BaseDirectory, "layouts", "ak820pro-ansi.json");

    [Fact]
    public void Ansi_layout_has_every_lit_key_once()
    {
        var layout = KeyboardLayout.Load(AnsiLayoutPath);

        Assert.Equal(81, layout.Keys.Count);
        Assert.Equal(layout.Keys.Count, layout.Keys.Select(key => key.LedIndex).Distinct().Count());
        Assert.Equal(layout.Keys.Count, layout.Keys.Select(key => (key.Row, key.Column)).Distinct().Count());
    }

    [Fact]
    public void Ansi_layout_starts_with_the_function_row()
    {
        var layout = KeyboardLayout.Load(AnsiLayoutPath);

        Assert.Equal(new LayoutKey("Esc", 0, 0, 0, 0x29), layout.Keys[0]);
        Assert.Equal("Del", layout.Keys[13].Name);
    }

    [Fact]
    public void IndexOf_finds_keys_by_name_ignoring_case()
    {
        var layout = KeyboardLayout.Load(AnsiLayoutPath);

        Assert.Equal(13, layout.IndexOf("del"));
        Assert.Equal(-1, layout.IndexOf("NoSuchKey"));
    }
}
