using Ak820Driver.App.Services;

namespace Ak820Driver.App.ViewModels;

public sealed class DevicePageViewModel(KeyboardService keyboard) : PageViewModel("Keyboard", "⌨")
{
    public KeyboardService Keyboard { get; } = keyboard;
}
