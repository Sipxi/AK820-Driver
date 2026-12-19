using KeyPulse.Core.Devices;

namespace KeyPulse.Cli.Commands;

/// <summary>Finds the control collection of an attached AK820 for a given connection.</summary>
internal sealed class ControlCollectionLocator(IHidCollectionEnumerator enumerator)
{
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
