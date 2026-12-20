using Ak820Driver.App.Services;

namespace Ak820Driver.App.ViewModels;

public sealed class DevicePageViewModel(KeyboardService keyboard, ScreenClockController screenClock) : PageViewModel("Keyboard", "⌨")
{
    public KeyboardService Keyboard { get; } = keyboard;

    public ScreenClockController ScreenClock { get; } = screenClock;
}
