using Ak820Driver.Core.Devices;
using HidSharp;

namespace Ak820Driver.Device.Discovery;

/// <summary>
/// Converts a HidSharp device into a <see cref="HidCollectionInfo"/>. Every metadata read is
/// guarded, because some collections (e.g. system keyboards) refuse parts of it.
/// </summary>
internal static class HidCollectionInfoReader
{
    public static HidCollectionInfo Read(HidDevice device) => new(
        VendorId: (ushort)device.VendorID,
        ProductId: (ushort)device.ProductID,
        ProductName: TryRead(device.GetProductName),
        Manufacturer: TryRead(device.GetManufacturer),
        DevicePath: device.DevicePath,
        TopLevelUsages: TryRead(() => ReadTopLevelUsages(device)) ?? [],
        MaxInputReportLength: TryRead(device.GetMaxInputReportLength),
        MaxOutputReportLength: TryRead(device.GetMaxOutputReportLength),
        MaxFeatureReportLength: TryRead(device.GetMaxFeatureReportLength));

    private static IReadOnlyList<HidUsage> ReadTopLevelUsages(HidDevice device) =>
        device.GetReportDescriptor().DeviceItems
            .SelectMany(item => item.Usages.GetAllValues())
            .Select(HidUsage.FromCombined)
            .Distinct()
            .ToList();

    private static TValue? TryRead<TValue>(Func<TValue> read)
    {
        try
        {
            return read();
        }
        catch (Exception exception) when (IsMetadataReadFailure(exception))
        {
            return default;
        }
    }

    private static bool IsMetadataReadFailure(Exception exception) =>
        exception is IOException
            or UnauthorizedAccessException
            or NotSupportedException
            or InvalidOperationException;
}
