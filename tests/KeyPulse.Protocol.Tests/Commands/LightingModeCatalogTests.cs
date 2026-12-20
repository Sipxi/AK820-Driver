using KeyPulse.Protocol.Commands;

namespace KeyPulse.Protocol.Tests.Commands;

public sealed class LightingModeCatalogTests
{
    [Fact]
    public void Modes_have_unique_ids_and_start_with_off_and_static()
    {
        var ids = LightingModeCatalog.Modes.Select(mode => mode.Id).ToArray();

        Assert.Equal(ids.Length, ids.Distinct().Count());
        Assert.Equal([LightingModeCatalog.OffModeId, LightingModeCatalog.StaticModeId], ids[..2]);
        Assert.Equal(19, ids.Length);
    }

    [Fact]
    public void Custom_mode_is_not_offered_as_a_plain_mode()
    {
        Assert.Null(LightingModeCatalog.Find(LightingModeCatalog.CustomModeId));
    }

    [Fact]
    public void Off_and_static_are_not_animated()
    {
        Assert.False(LightingModeCatalog.Find(LightingModeCatalog.OffModeId)!.UsesSpeed);
        Assert.False(LightingModeCatalog.Find(LightingModeCatalog.StaticModeId)!.UsesSpeed);
    }
}
