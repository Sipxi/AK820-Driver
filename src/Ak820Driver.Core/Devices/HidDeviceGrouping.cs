namespace Ak820Driver.Core.Devices;

/// <summary>Groups HID collections into physical devices.</summary>
public static class HidDeviceGrouping
{
    /// <summary>Groups collections by vendor and product ID, sorted by ID, collections sorted by path.</summary>
    /// <param name="collections">Collections from any number of devices.</param>
    /// <returns>One list of collections per device.</returns>
    public static IReadOnlyList<IReadOnlyList<HidCollectionInfo>> ByProduct(IEnumerable<HidCollectionInfo> collections) =>
        collections
            .GroupBy(collection => (collection.VendorId, collection.ProductId))
            .OrderBy(device => device.Key.VendorId)
            .ThenBy(device => device.Key.ProductId)
            .Select(device => (IReadOnlyList<HidCollectionInfo>)device
                .OrderBy(collection => collection.DevicePath, StringComparer.Ordinal)
                .ToList())
            .ToList();
}
