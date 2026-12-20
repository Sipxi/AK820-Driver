namespace Ak820Driver.Core.Devices;

/// <summary>
/// HID protocol family of an AK820-family device, recognised by its vendor collections
/// (docs/COMPARISON_MODDER.md §1).
/// </summary>
public enum ProtocolProfile
{
    /// <summary>No known combination of vendor collections.</summary>
    Unknown,

    /// <summary>Wired web protocol: AA/55 frames on 0xFF68, TFT upload on 0xFF67.</summary>
    WebProtocolWired,

    /// <summary>Wired legacy protocol: 04-prefixed feature reports on 0xFF13, no 0xFF67.</summary>
    LegacyFeatureReports,

    /// <summary>2.4 GHz dongle with 64-byte reports on 0xFF60; the web driver uses AA/55 frames.</summary>
    WebProtocolDongle,

    /// <summary>Old 2.4 GHz receiver with 32-byte checksummed reports on 0xFF60.</summary>
    LegacyReceiver,
}
