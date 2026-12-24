using Ak820Driver.Core.Profiles;

namespace Ak820Driver.Core.Tests.Profiles;

public sealed class AppProfileSwitcherTests
{
    private static readonly LightingSelection Usual = new(LightingSource.Music, "spectrum", "lofi", "ambient", "classic");
    private static readonly AppProfileRule Game = new("game", new ProfileLighting(LightingSource.Live, "ripples", "lofi"));
    private static readonly AppProfileRule Editor = new("editor", new ProfileLighting(LightingSource.Keyboard));

    private readonly AppProfileSwitcher switcher = new();

    [Fact]
    public void A_program_without_a_profile_changes_nothing()
    {
        Assert.Null(switcher.SwitchTo(null, Usual));
        Assert.Null(switcher.Usual);
    }

    [Fact]
    public void A_profile_replaces_only_what_it_asks_for()
    {
        var shown = switcher.SwitchTo(Game, Usual);

        Assert.Equal(Usual with { Source = LightingSource.Live, LiveMode = "ripples", LivePalette = "lofi" }, shown);
        Assert.Equal(Usual, switcher.Usual);
        Assert.Equal(Game, switcher.ActiveRule);
    }

    [Fact]
    public void Leaving_the_program_brings_the_usual_lighting_back_once()
    {
        var shown = switcher.SwitchTo(Game, Usual)!;

        Assert.Equal(Usual, switcher.SwitchTo(null, shown));
        Assert.Null(switcher.SwitchTo(null, Usual));
        Assert.Null(switcher.ActiveRule);
    }

    [Fact]
    public void Going_from_one_profile_to_another_starts_from_the_usual_lighting()
    {
        var shownForGame = switcher.SwitchTo(Game, Usual)!;
        var shownForEditor = switcher.SwitchTo(Editor, shownForGame)!;

        Assert.Equal(Usual with { Source = LightingSource.Keyboard }, shownForEditor);
        Assert.Equal(Usual, switcher.SwitchTo(null, shownForEditor));
    }

    [Fact]
    public void Changes_made_by_hand_end_with_the_profile()
    {
        var changedByHand = switcher.SwitchTo(Game, Usual)! with { Source = LightingSource.Music, MusicEffect = "vu" };

        Assert.Equal(Usual, switcher.SwitchTo(null, changedByHand));
    }

    [Fact]
    public void Lighting_without_names_keeps_the_usual_effect_and_palette()
    {
        var music = new ProfileLighting(LightingSource.Music);

        Assert.Equal(Usual, music.ApplyTo(Usual with { Source = LightingSource.Keyboard }));
    }

    [Theory]
    [InlineData("game", true)]
    [InlineData("GAME", true)]
    [InlineData("game2", false)]
    [InlineData(null, false)]
    public void Rules_match_the_whole_program_name(string? program, bool matches)
    {
        Assert.Equal(matches, Game.Matches(program));
    }
}
