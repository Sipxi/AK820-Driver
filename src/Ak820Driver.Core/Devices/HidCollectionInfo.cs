namespace Ak820Driver.Core.Devices;

/// <summary>
/// Read-only description of one HID top-level collection as the OS exposes it.
/// On Windows every top-level collection gets its own device path.
/// </summary>
/// <param name="VendorId">USB vendor ID.</param>
/// <param name="ProductId">USB product ID.</param>
/// <param name="ProductName">Product string, or <c>null</c> if it could not be read.</param>
/// <param name="Manufacturer">Manufacturer string, or <c>null</c> if it could not be read.</param>
/// <param name="DevicePath">OS device path of this collection.</param>
/// <param name="TopLevelUsages">Top-level usages found in the report descriptor.</param>
/// <param name="MaxInputReportLength">Largest input report in bytes, including the report ID byte.</param>
/// <param name="MaxOutputReportLength">Largest output report in bytes, including the report ID byte.</param>
/// <param name="MaxFeatureReportLength">Largest feature report in bytes, including the report ID byte.</param>
public sealed record HidCollectionInfo(
    ushort VendorId,
    ushort ProductId,
    string? ProductName,
    string? Manufacturer,
    string DevicePath,
    IReadOnlyList<HidUsage> TopLevelUsages,
    int MaxInputReportLength,
    int MaxOutputReportLength,
    int MaxFeatureReportLength);
