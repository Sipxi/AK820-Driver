namespace Ak820Driver.Core.Devices;

/// <summary>
/// Lists HID collections without opening them for I/O. Implementations must never write to a device.
/// </summary>
public interface IHidCollectionEnumerator
{
    /// <summary>Enumerates the HID collections currently attached to the machine.</summary>
    /// <param name="vendorIdFilter">Only return collections with this vendor ID; <c>null</c> returns all.</param>
    /// <returns>A snapshot of the attached collections.</returns>
    IReadOnlyList<HidCollectionInfo> EnumerateCollections(ushort? vendorIdFilter);
}
