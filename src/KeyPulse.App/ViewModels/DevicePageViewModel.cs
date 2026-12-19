using KeyPulse.App.Services;

namespace KeyPulse.App.ViewModels;

public sealed class DevicePageViewModel(KeyboardService keyboard) : PageViewModel("Keyboard", "⌨")
{
    public KeyboardService Keyboard { get; } = keyboard;
}
