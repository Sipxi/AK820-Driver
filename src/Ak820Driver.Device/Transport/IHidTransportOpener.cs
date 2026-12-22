using Ak820Driver.Core.Devices;
using Ak820Driver.Protocol;

namespace Ak820Driver.Device.Transport;

/// <summary>Opens collections for I/O. Lets tests put a simulated keyboard where the real one would be.</summary>
public interface IHidTransportOpener
{
    /// <summary>Opens a collection that may send only the given opcodes.</summary>
    /// <param name="collection">The collection to open.</param>
    /// <param name="allowedOpcodes">Opcodes this transport may send.</param>
    /// <returns>An open transport the caller disposes.</returns>
    IHidTransport Open(HidCollectionInfo collection, IReadOnlySet<Opcode> allowedOpcodes);
}
