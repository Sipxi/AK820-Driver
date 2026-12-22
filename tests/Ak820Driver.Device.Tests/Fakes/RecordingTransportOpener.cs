using Ak820Driver.Core.Devices;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol;

namespace Ak820Driver.Device.Tests.Fakes;

/// <summary>Hands out one fake transport per usage page and remembers what each was allowed to send.</summary>
internal sealed class RecordingTransportOpener(IReadOnlyDictionary<ushort, IHidTransport> transportByUsagePage) : IHidTransportOpener
{
    public List<(ushort UsagePage, IReadOnlySet<Opcode> AllowedOpcodes)> Opened { get; } = [];

    public IHidTransport Open(HidCollectionInfo collection, IReadOnlySet<Opcode> allowedOpcodes)
    {
        var usagePage = collection.TopLevelUsages[0].Page;
        Opened.Add((usagePage, allowedOpcodes));
        return transportByUsagePage[usagePage];
    }
}
