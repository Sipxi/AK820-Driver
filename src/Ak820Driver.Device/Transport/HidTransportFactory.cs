using Ak820Driver.Core.Devices;
using Ak820Driver.Device.Logging;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Device.Transport;

/// <summary>
/// The only way to open a real device: the returned transport is always guarded by a safety policy
/// and logs what actually went out.
/// </summary>
public static class HidTransportFactory
{
    /// <summary>Opens a collection for I/O.</summary>
    /// <param name="collection">The control collection to open.</param>
    /// <param name="policy">Opcodes this session may send.</param>
    /// <param name="packetLog">Where sent and received reports are recorded.</param>
    /// <returns>A guarded, logging transport.</returns>
    public static IHidTransport Open(HidCollectionInfo collection, OpcodeSafetyPolicy policy, IPacketLog packetLog)
    {
        ArgumentNullException.ThrowIfNull(collection);
        var deviceTransport = HidSharpTransport.Open(collection);
        return new SafetyGuardedTransport(new LoggingTransport(deviceTransport, packetLog), policy);
    }
}
