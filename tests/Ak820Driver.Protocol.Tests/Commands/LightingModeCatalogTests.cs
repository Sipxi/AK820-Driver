using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Protocol.Tests.Commands;

public sealed class LightingModeCatalogTests
{
    [Fact]
    public void Modes_have_unique_ids_and_start_with_off_and_static()
    {
        var ids = LightingModeCatalog.Modes.Select(mode => mode.Id).ToArray();

        Assert.Equal(ids.Length, ids.Distinct().Count());
        Assert.Equal([LightingModeCatalog.OffModeId, LightingModeCatalog.StaticModeId], ids[..2]);
        Assert.Equal(20, ids.Length);
    }

    [Fact]
    public void Per_key_mode_is_last_and_dark_on_press_is_gone()
    {
        Assert.Equal(LightingModeCatalog.CustomModeId, LightingModeCatalog.Modes[^1].Id);
        Assert.Null(LightingModeCatalog.Find(3));
    }

    [Fact]
    public void Off_and_static_are_not_animated()
    {
        Assert.False(LightingModeCatalog.Find(LightingModeCatalog.OffModeId)!.UsesSpeed);
        Assert.False(LightingModeCatalog.Find(LightingModeCatalog.StaticModeId)!.UsesSpeed);
    }
}
