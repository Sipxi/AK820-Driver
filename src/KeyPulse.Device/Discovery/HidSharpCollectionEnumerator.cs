using HidSharp;
using KeyPulse.Core.Devices;

namespace KeyPulse.Device.Discovery;

/// <summary>
/// Enumerates HID collections through HidSharp. Only reads OS metadata and report descriptors;
/// it never opens a stream and never writes to a device.
/// </summary>
public sealed class HidSharpCollectionEnumerator : IHidCollectionEnumerator
{
    /// <inheritdoc />
    public IReadOnlyList<HidCollectionInfo> EnumerateCollections(ushort? vendorIdFilter) =>
        DeviceList.Local
            .GetHidDevices(vendorIdFilter)
            .Select(HidCollectionInfoReader.Read)
            .ToList();
}
