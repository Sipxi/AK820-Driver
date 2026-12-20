namespace Ak820Driver.Core.Devices;

/// <summary>
/// Catalog of AJAZZ AK820-family product IDs and the roles of their vendor collections.
/// Source: docs/RESEARCH_NOTES.md §2. Entries tagged [JS] are unverified.
/// </summary>
public static class KnownDevices
{
    /// <summary>Sonix / Microdia vendor ID. Shared with many unrelated devices (e.g. webcams).</summary>
    public const ushort SonixVendorId = 0x0C45;

    private static readonly Dictionary<ushort, string> VendorUsagePageRoles = new()
    {
        [0xFF60] = "dongle control",
        [0xFF59] = "dongle secondary, purpose unknown",
        [0xFF68] = "web protocol control, or legacy TFT data",
        [0xFF67] = "web protocol TFT upload",
        [0xFF13] = "legacy feature-report control",
        [0xFF70] = "purpose unknown",
    };

    /// <summary>All product IDs we know of, under <see cref="SonixVendorId"/>.</summary>
    public static IReadOnlyList<KnownProduct> Products { get; } =
    [
        // 2.4 GHz receivers (docs/COMPARISON_MODDER.md §1-2).
        new(0xFEFA, "2.4G dongle (new rev, music v2 configs)", ConnectionKind.Dongle24G, "[OBS]"),
        new(0xFDFD, "2.4G receiver (old rev, 32-byte reports)", ConnectionKind.Dongle24G, "[EXT]"),
        new(0xFEFE, "2.4G dongle or Bluetooth (sources disagree)", ConnectionKind.Unknown, "[EXT]"),

        // Newer wired revision, music v2 (COMPARISON_MODDER §2).
        new(0x880D, "AK820 wired, ANSI (AK820_0d)", ConnectionKind.Wired, "[OBS]"),
        new(0x880E, "AK820 wired, ISO-EN", ConnectionKind.Wired, "[JS]"),
        new(0x880F, "AK820 wired, ISO-DE", ConnectionKind.Wired, "[JS]"),
        new(0x8810, "AK820 wired, ISO-FR", ConnectionKind.Wired, "[JS]"),
        new(0x8811, "AK820 wired, ISO-ES", ConnectionKind.Wired, "[JS]"),
        new(0x8812, "AK820 wired, EN (8812)", ConnectionKind.Wired, "[JS]"),

        // Older wired revisions, music v1, families A/B (RESEARCH_NOTES §2, COMPARISON_MODDER §1).
        new(0x8009, "AK820 wired (old rev)", ConnectionKind.Wired, "[EXT]"),
        new(0x800A, "AK820 / 820PRO wired (old rev)", ConnectionKind.Wired, "[EXT]"),
        new(0x8049, "820PRO wired (deText config)", ConnectionKind.Wired, "[JS]"),
        new(0x8099, "AK820 wired, US (fw 1.14?)", ConnectionKind.Wired, "[JS]"),
        new(0x2729, "AK820 family / MAX (unverified)", ConnectionKind.Unknown, "[JS]"),
        new(0x8006, "AK820 internal PID (reported by GET_DEVICE_INFO on 0x880D)", ConnectionKind.Unknown, "[OBS]"),
        new(0x800C, "AK820 family / MAX (unverified)", ConnectionKind.Unknown, "[JS]"),
        new(0x800D, "AK820 family / MAX (unverified)", ConnectionKind.Unknown, "[JS]"),
    ];

    /// <summary>Looks up a product by vendor and product ID.</summary>
    /// <param name="vendorId">USB vendor ID.</param>
    /// <param name="productId">USB product ID.</param>
    /// <returns>The known product, or <c>null</c> when it is not an AK820-family ID.</returns>
    public static KnownProduct? FindProduct(ushort vendorId, ushort productId) =>
        vendorId == SonixVendorId
            ? Products.FirstOrDefault(product => product.ProductId == productId)
            : null;

    /// <summary>
    /// Returns what a vendor-defined collection is known to be used for (COMPARISON_MODDER.md §1).
    /// Only the usage page is matched, because the usage IDs of FF13/FF67/FF68 are not documented.
    /// </summary>
    /// <param name="usage">A top-level usage.</param>
    /// <returns>A short role description, or <c>null</c> if unknown.</returns>
    public static string? DescribeVendorUsage(HidUsage usage) =>
        VendorUsagePageRoles.GetValueOrDefault(usage.Page);
}
