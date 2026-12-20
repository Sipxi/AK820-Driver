using System.Text;
using Ak820Driver.Core.Devices;

namespace Ak820Driver.Cli.Commands;

/// <summary>Formats one physical device and its HID collections for the console.</summary>
internal sealed class HidDeviceFormatter
{
    public string Format(IReadOnlyList<HidCollectionInfo> deviceCollections)
    {
        var firstCollection = deviceCollections[0];
        var detection = ProtocolProfileClassifier.Classify(deviceCollections);
        var text = new StringBuilder();

        text.AppendLine($"{firstCollection.VendorId:X4}:{firstCollection.ProductId:X4}  \"{firstCollection.ProductName ?? "(no name)"}\" by \"{firstCollection.Manufacturer ?? "?"}\"");
        text.AppendLine($"  known as : {DescribeKnownProduct(firstCollection)}");
        text.AppendLine($"  profile  : {detection.Profile}");

        foreach (var collection in deviceCollections)
        {
            var controlMarker = ReferenceEquals(collection, detection.ControlCollection) ? "  <- control" : string.Empty;
            text.AppendLine($"  - {DescribeUsages(collection)}  in {collection.MaxInputReportLength} / out {collection.MaxOutputReportLength} / feature {collection.MaxFeatureReportLength}{controlMarker}");
        }

        return text.ToString();
    }

    private static string DescribeKnownProduct(HidCollectionInfo collection) =>
        KnownDevices.FindProduct(collection.VendorId, collection.ProductId) is { } product
            ? $"{product.Name} {product.Evidence}"
            : "unknown product";

    private static string DescribeUsages(HidCollectionInfo collection) =>
        collection.TopLevelUsages.Count == 0
            ? "(no report descriptor)"
            : string.Join(", ", collection.TopLevelUsages.Select(DescribeUsage));

    private static string DescribeUsage(HidUsage usage) =>
        KnownDevices.DescribeVendorUsage(usage) is { } role ? $"{usage} ({role})" : usage.ToString();
}
