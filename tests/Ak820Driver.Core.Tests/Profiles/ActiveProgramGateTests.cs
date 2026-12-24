using Ak820Driver.Core.Profiles;

namespace Ak820Driver.Core.Tests.Profiles;

public sealed class ActiveProgramGateTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

    private readonly ActiveProgramGate gate = new(TimeSpan.FromSeconds(1));

    private bool Observe(string? program, double seconds) => gate.Observe(program, Start.AddSeconds(seconds));

    [Fact]
    public void A_program_counts_once_it_has_stayed_in_front()
    {
        Assert.False(Observe("game", 0));
        Assert.False(Observe("game", 0.5));
        Assert.True(Observe("game", 1));
        Assert.False(Observe("game", 1.5));
        Assert.Equal("game", gate.Settled);
    }

    [Fact]
    public void A_quick_switch_away_and_back_changes_nothing()
    {
        Observe("game", 0);
        Observe("game", 1);

        Assert.False(Observe("browser", 1.5));
        Assert.False(Observe("game", 2));
        Assert.False(Observe("browser", 2.6));
        Assert.Equal("game", gate.Settled);
    }

    [Fact]
    public void Passing_through_several_programs_restarts_the_wait()
    {
        Observe("explorer", 0);

        Assert.False(Observe("browser", 0.9));
        Assert.False(Observe("browser", 1.8));
        Assert.True(Observe("browser", 1.9));
    }

    [Fact]
    public void No_program_in_front_keeps_the_last_one()
    {
        Observe("game", 0);
        Observe("game", 1);

        Assert.False(Observe(null, 2));
        Assert.False(Observe(null, 10));
        Assert.Equal("game", gate.Settled);
    }

    [Fact]
    public void Names_are_compared_without_case()
    {
        Observe("Game", 0);
        Observe("GAME", 1);

        Assert.False(Observe("game", 5));
    }

    [Fact]
    public void After_a_reset_the_same_program_settles_again()
    {
        Observe("game", 0);
        Observe("game", 1);
        gate.Reset();

        Assert.False(Observe("game", 2));
        Assert.True(Observe("game", 3));
    }
}
