using Ak820Driver.Core.Devices;

namespace Ak820Driver.Device.Discovery;

/// <summary>Finds the control collection of an attached AK820 for a given connection. Enumerates only; opens nothing.</summary>
public sealed class ControlCollectionLocator(IHidCollectionEnumerator enumerator)
{
    /// <summary>Looks for the keyboard on the given connection.</summary>
    /// <param name="target">Cable or dongle.</param>
    /// <returns>The detection with a control collection, or null when nothing suitable is attached.</returns>
    public ProtocolProfileDetection? Find(ConnectionTarget target)
    {
        var wantedProfile = target == ConnectionTarget.Wired
            ? ProtocolProfile.WebProtocolWired
            : ProtocolProfile.WebProtocolDongle;

        return HidDeviceGrouping.ByProduct(enumerator.EnumerateCollections(KnownDevices.SonixVendorId))
            .Where(device => KnownDevices.FindProduct(device[0].VendorId, device[0].ProductId) is not null)
            .Select(ProtocolProfileClassifier.Classify)
            .FirstOrDefault(detection => detection.Profile == wantedProfile && detection.ControlCollection is not null);
    }
}
