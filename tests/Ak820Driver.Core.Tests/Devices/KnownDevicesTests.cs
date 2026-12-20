using Ak820Driver.Core.Devices;

namespace Ak820Driver.Core.Tests.Devices;

public sealed class KnownDevicesTests
{
    [Fact]
    public void Dongle_product_is_known()
    {
        Assert.NotNull(KnownDevices.FindProduct(KnownDevices.SonixVendorId, 0xFEFA));
    }

    [Fact]
    public void Known_product_id_under_other_vendor_is_unknown()
    {
        Assert.Null(KnownDevices.FindProduct(0x1234, 0xFEFA));
    }

    [Theory]
    [InlineData(0xFF13, "legacy")]
    [InlineData(0xFF67, "TFT upload")]
    [InlineData(0xFF60, "dongle control")]
    public void Vendor_usage_pages_get_a_role_hint(int usagePage, string expectedFragment)
    {
        var role = KnownDevices.DescribeVendorUsage(new HidUsage((ushort)usagePage, 0x01));

        Assert.NotNull(role);
        Assert.Contains(expectedFragment, role, StringComparison.Ordinal);
    }

    [Fact]
    public void Standard_keyboard_usage_has_no_role_hint()
    {
        Assert.Null(KnownDevices.DescribeVendorUsage(new HidUsage(0x01, 0x06)));
    }

    [Fact]
    public void Combined_usage_is_split_into_page_and_id()
    {
        Assert.Equal(new HidUsage(0xFF60, 0x61), HidUsage.FromCombined(0xFF60_0061));
        Assert.Equal("0xFF60/0x61", HidUsage.FromCombined(0xFF60_0061).ToString());
    }
}
