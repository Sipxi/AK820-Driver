using Ak820Driver.Core.Hotkeys;
using Ak820Driver.Core.Settings;

namespace Ak820Driver.Core.Tests.Hotkeys;

public sealed class HotkeySettingsTests
{
    [Fact]
    public void Every_action_has_its_own_default_gesture()
    {
        var gestures = Enum.GetValues<HotkeyAction>().Select(HotkeySettings.Default.GestureFor).ToArray();

        Assert.Equal(gestures.Length, gestures.Distinct().Count());
    }

    [Fact]
    public void An_unreadable_gesture_falls_back_to_the_default()
    {
        var settings = new HotkeySettings(NextEffect: "Ctrl+C");

        Assert.Equal("Ctrl+Alt+Shift+E", settings.GestureFor(HotkeyAction.NextEffect).ToString());
    }
}
