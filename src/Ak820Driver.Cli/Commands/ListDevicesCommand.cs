using Ak820Driver.Core.Devices;

namespace Ak820Driver.Cli.Commands;

/// <summary>Implements <c>keypulse list</c>: prints attached HID devices and their collections. Sends nothing.</summary>
internal sealed class ListDevicesCommand(IHidCollectionEnumerator enumerator, HidDeviceFormatter formatter)
{
    public int Execute(bool includeAllVendors, TextWriter output)
    {
        ushort? vendorIdFilter = includeAllVendors ? null : KnownDevices.SonixVendorId;
        var devices = HidDeviceGrouping.ByProduct(enumerator.EnumerateCollections(vendorIdFilter));

        if (devices.Count == 0)
        {
            output.WriteLine(includeAllVendors
                ? "No HID devices found."
                : $"No HID devices with vendor 0x{KnownDevices.SonixVendorId:X4}. Is the keyboard or dongle plugged in?");
            return 0;
        }

        foreach (var deviceCollections in devices)
        {
            output.WriteLine(formatter.Format(deviceCollections));
        }

        output.WriteLine($"{devices.Count} device(s). Nothing was sent to any device.");
        return 0;
    }
}
