using Ak820Driver.Core.Devices;

namespace Ak820Driver.Core.Tests.Devices;

public sealed class ProtocolProfileClassifierTests
{
    private const ushort WiredAnsiProductId = 0x880D;
    private const ushort DongleProductId = 0xFEFA;

    [Fact]
    public void Observed_wired_880D_is_web_protocol_with_FF68_control()
    {
        var control = Collection(WiredAnsiProductId, 0xFF68, outputLength: 65);
        HidCollectionInfo[] collections =
        [
            Collection(WiredAnsiProductId, 0x0001, outputLength: 2, usageId: 0x06),
            Collection(WiredAnsiProductId, 0xFF67, outputLength: 4105),
            control,
            Collection(WiredAnsiProductId, 0xFF70, outputLength: 65, usageId: 0x71),
        ];

        var detection = ProtocolProfileClassifier.Classify(collections);

        Assert.Equal(ProtocolProfile.WebProtocolWired, detection.Profile);
        Assert.Same(control, detection.ControlCollection);
    }

    [Fact]
    public void FF13_without_FF67_is_legacy_feature_reports()
    {
        var control = Collection(0x800A, 0xFF13, outputLength: 65);
        HidCollectionInfo[] collections = [control, Collection(0x800A, 0xFF68, outputLength: 4097)];

        var detection = ProtocolProfileClassifier.Classify(collections);

        Assert.Equal(ProtocolProfile.LegacyFeatureReports, detection.Profile);
        Assert.Same(control, detection.ControlCollection);
    }

    [Fact]
    public void Observed_dongle_with_64_byte_FF60_is_web_protocol_dongle()
    {
        var control = Collection(DongleProductId, 0xFF60, outputLength: 65);
        HidCollectionInfo[] collections = [control, Collection(DongleProductId, 0xFF59, outputLength: 65)];

        var detection = ProtocolProfileClassifier.Classify(collections);

        Assert.Equal(ProtocolProfile.WebProtocolDongle, detection.Profile);
        Assert.Same(control, detection.ControlCollection);
    }

    [Fact]
    public void Receiver_with_32_byte_FF60_is_legacy_receiver()
    {
        HidCollectionInfo[] collections = [Collection(0xFDFD, 0xFF60, outputLength: 33)];

        Assert.Equal(ProtocolProfile.LegacyReceiver, ProtocolProfileClassifier.Classify(collections).Profile);
    }

    [Fact]
    public void FF68_alone_is_not_trusted_as_control()
    {
        HidCollectionInfo[] collections = [Collection(0x800A, 0xFF68, outputLength: 65)];

        var detection = ProtocolProfileClassifier.Classify(collections);

        Assert.Equal(ProtocolProfile.Unknown, detection.Profile);
        Assert.Null(detection.ControlCollection);
    }

    private static HidCollectionInfo Collection(ushort productId, ushort usagePage, int outputLength, ushort usageId = 0x61) =>
        new(KnownDevices.SonixVendorId, productId, "AK820", "hfdic", $@"\\?\hid#{productId:X4}#{usagePage:X4}",
            [new HidUsage(usagePage, usageId)], 65, outputLength, 0);
}
