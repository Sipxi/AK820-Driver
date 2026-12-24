using Ak820Driver.Device.Discovery;
using Ak820Driver.Protocol;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Device.Streaming;

/// <summary>What a stream connection may send, per connection. Each set includes that connection's live stream.</summary>
/// <param name="Dongle">Allowed opcodes over the 2.4G dongle.</param>
/// <param name="Wired">Allowed opcodes over the USB cable.</param>
public sealed record StreamPermissions(IReadOnlySet<Opcode> Dongle, IReadOnlySet<Opcode> Wired)
{
    /// <summary>Live frames only: device info, the stored effect and the stream.</summary>
    public static StreamPermissions LiveFramesOnly { get; } = new(OpcodeAllowlists.LiveFrameStream, OpcodeAllowlists.WiredLiveFrameStream);

    /// <summary>Everything the desktop app needs, including key, Fn-layer and macro writes the user confirms.</summary>
    public static StreamPermissions DesktopApp { get; } = new(OpcodeAllowlists.DesktopApp, OpcodeAllowlists.DesktopAppWired);

    /// <summary>The set for one connection.</summary>
    /// <param name="target">Cable or dongle.</param>
    /// <returns>The allowed opcodes.</returns>
    public IReadOnlySet<Opcode> For(ConnectionTarget target) => target == ConnectionTarget.Wired ? Wired : Dongle;
}
