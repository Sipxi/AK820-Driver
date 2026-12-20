using Ak820Driver.Core.Devices;

namespace Ak820Driver.Device.Discovery;

/// <summary>Finds the screen upload collection (usage page 0xFF67) of a cable-connected AK820. Enumerates only.</summary>
public sealed class ScreenCollectionLocator(IHidCollectionEnumerator enumerator)
{
    private const ushort ScreenUploadPage = 0xFF67;

    /// <summary>Looks for the collection. The dongle has none: the official driver uploads pictures only over the cable.</summary>
    /// <returns>The collection, or null when no board is plugged in by cable.</returns>
    public HidCollectionInfo? FindWired() =>
        HidDeviceGrouping.ByProduct(enumerator.EnumerateCollections(KnownDevices.SonixVendorId))
            .Where(device => KnownDevices.FindProduct(device[0].VendorId, device[0].ProductId) is not null)
            .Where(device => ProtocolProfileClassifier.Classify(device).Profile == ProtocolProfile.WebProtocolWired)
            .SelectMany(device => device)
            .FirstOrDefault(collection => collection.TopLevelUsages.Any(usage => usage.Page == ScreenUploadPage));
}
