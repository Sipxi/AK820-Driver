using Ak820Driver.Core.Devices;

namespace Ak820Driver.Device.Tests.Fakes;

/// <summary>Reports a fixed set of collections, like a machine with known devices plugged in.</summary>
internal sealed class FixedCollectionEnumerator(params HidCollectionInfo[] collections) : IHidCollectionEnumerator
{
    public IReadOnlyList<HidCollectionInfo> EnumerateCollections(ushort? vendorIdFilter) =>
        collections.Where(collection => vendorIdFilter is null || collection.VendorId == vendorIdFilter).ToArray();

    public static HidCollectionInfo Collection(ushort productId, ushort usagePage, int outputLength, ushort usageId = 0x61) =>
        new(0x0C45, productId, "AK820", "AJAZZ", $"path-{productId:X4}-{usagePage:X4}", [new HidUsage(usagePage, usageId)], 65, outputLength, 0);
}
