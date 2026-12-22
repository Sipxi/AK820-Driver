using Ak820Driver.Core.Devices;
using Ak820Driver.Device.Logging;
using Ak820Driver.Protocol;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Device.Transport;

/// <summary>Opens real devices through <see cref="HidTransportFactory"/>: guarded and logged.</summary>
/// <param name="packetLog">Where sent and received reports are recorded.</param>
public sealed class GuardedHidTransportOpener(IPacketLog packetLog) : IHidTransportOpener
{
    /// <inheritdoc />
    public IHidTransport Open(HidCollectionInfo collection, IReadOnlySet<Opcode> allowedOpcodes) =>
        HidTransportFactory.Open(collection, new OpcodeSafetyPolicy(allowedOpcodes), packetLog);
}
