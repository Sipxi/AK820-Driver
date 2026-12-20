using Ak820Driver.Core.Layouts;

namespace Ak820Driver.Core.Tests.Layouts;

public sealed class KeyboardLayoutTests
{

    [Fact]
    public void Ansi_layout_has_every_lit_key_once()
    {
        var layout = KnownLayouts.Ak820ProAnsi;

        Assert.Equal(81, layout.Keys.Count);
        Assert.Equal(layout.Keys.Count, layout.Keys.Select(key => key.LedIndex).Distinct().Count());
        Assert.Equal(layout.Keys.Count, layout.Keys.Select(key => (key.Row, key.Column)).Distinct().Count());
    }

    [Fact]
    public void Ansi_layout_starts_with_the_function_row()
    {
        var layout = KnownLayouts.Ak820ProAnsi;

        Assert.Equal(new LayoutKey("Esc", "Esc", 0, 0, 0, 0, 0, 1, 0x29), layout.Keys[0]);
        Assert.Equal("Del", layout.Keys[13].Name);
    }

    [Fact]
    public void IndexOf_finds_keys_by_name_ignoring_case()
    {
        var layout = KnownLayouts.Ak820ProAnsi;

        Assert.Equal(13, layout.IndexOf("del"));
        Assert.Equal(-1, layout.IndexOf("NoSuchKey"));
    }

    [Fact]
    public void Keys_do_not_overlap_each_other_or_the_screen()
    {
        var layout = KnownLayouts.Ak820ProAnsi;
        var areas = layout.Keys.Select(key => (key.Name, Area: new LayoutArea(key.X, key.Y, key.Width, 1)))
            .Append((Name: "screen", Area: layout.Screen!))
            .ToArray();

        foreach (var (name, area) in areas)
        {
            Assert.DoesNotContain(areas, other => other.Name != name && Overlaps(area, other.Area));
        }
    }

    [Fact]
    public void Ansi_board_is_about_sixteen_keys_wide_and_six_rows_high()
    {
        var layout = KnownLayouts.Ak820ProAnsi;

        Assert.InRange(layout.Width, 16, 16.5);
        Assert.InRange(layout.Height, 6, 6.5);
    }

    private static bool Overlaps(LayoutArea first, LayoutArea second) =>
        first.X < second.X + second.Width - 0.001 && second.X < first.X + first.Width - 0.001
        && first.Y < second.Y + second.Height - 0.001 && second.Y < first.Y + first.Height - 0.001;
}
