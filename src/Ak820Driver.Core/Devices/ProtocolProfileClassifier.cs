namespace Ak820Driver.Core.Devices;

/// <summary>
/// Classifies a physical device by the set of HID collections it exposes. The product ID is never
/// used for this: the same IDs appear on boards with different protocols.
/// </summary>
public static class ProtocolProfileClassifier
{
    private const ushort WebControlPage = 0xFF68;
    private const ushort WebTftPage = 0xFF67;
    private const ushort LegacyControlPage = 0xFF13;
    private const ushort DongleControlPage = 0xFF60;
    private const int DongleReportLength = 65;
    private const int LegacyReceiverReportLength = 33;

    /// <summary>Classifies the collections of ONE physical device (same VID/PID).</summary>
    /// <param name="deviceCollections">All collections of that device.</param>
    /// <returns>The profile and its control collection.</returns>
    public static ProtocolProfileDetection Classify(IReadOnlyCollection<HidCollectionInfo> deviceCollections)
    {
        ArgumentNullException.ThrowIfNull(deviceCollections);

        var legacyControl = FindByPage(deviceCollections, LegacyControlPage);
        var webControl = FindByPage(deviceCollections, WebControlPage);
        var hasWebTft = FindByPage(deviceCollections, WebTftPage) is not null;
        var dongleControl = FindByPage(deviceCollections, DongleControlPage);

        if (legacyControl is not null && !hasWebTft)
        {
            return new(ProtocolProfile.LegacyFeatureReports, legacyControl);
        }

        if (webControl is not null && hasWebTft)
        {
            return new(ProtocolProfile.WebProtocolWired, webControl);
        }

        return dongleControl?.MaxOutputReportLength switch
        {
            DongleReportLength => new(ProtocolProfile.WebProtocolDongle, dongleControl),
            LegacyReceiverReportLength => new(ProtocolProfile.LegacyReceiver, dongleControl),
            _ => new(ProtocolProfile.Unknown, null),
        };
    }

    private static HidCollectionInfo? FindByPage(IEnumerable<HidCollectionInfo> collections, ushort usagePage) =>
        collections.FirstOrDefault(collection => collection.TopLevelUsages.Any(usage => usage.Page == usagePage));
}
