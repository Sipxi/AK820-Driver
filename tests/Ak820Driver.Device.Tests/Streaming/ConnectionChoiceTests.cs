using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Streaming;
using Ak820Driver.Device.Tests.Fakes;

namespace Ak820Driver.Device.Tests.Streaming;

public sealed class ConnectionChoiceTests
{
    [Fact]
    public void The_cable_comes_before_the_dongle()
    {
        var choice = ChoiceWith([.. TestKeyboards.Dongle, .. TestKeyboards.Wired]);

        Assert.Equal([ConnectionTarget.Wired, ConnectionTarget.Dongle], choice.AttachedInOrder());
    }

    [Fact]
    public void Nothing_attached_means_no_candidates()
    {
        Assert.Empty(ChoiceWith([]).AttachedInOrder());
    }

    [Fact]
    public void A_dongle_connection_is_dropped_once_the_cable_is_plugged_in()
    {
        var choice = ChoiceWith([.. TestKeyboards.Dongle, .. TestKeyboards.Wired]);

        Assert.False(choice.ShouldKeep(ConnectionTarget.Dongle));
        Assert.True(choice.ShouldKeep(ConnectionTarget.Wired));
    }

    [Fact]
    public void A_cable_connection_is_dropped_once_the_cable_is_pulled()
    {
        Assert.False(ChoiceWith(TestKeyboards.Dongle).ShouldKeep(ConnectionTarget.Wired));
        Assert.True(ChoiceWith(TestKeyboards.Dongle).ShouldKeep(ConnectionTarget.Dongle));
    }

    private static ConnectionChoice ChoiceWith(Core.Devices.HidCollectionInfo[] collections) =>
        new(new ControlCollectionLocator(new FixedCollectionEnumerator(collections)));
}
