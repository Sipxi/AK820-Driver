namespace Ak820Driver.Core.Devices;

/// <summary>
/// A HID usage: usage page plus usage ID, e.g. the vendor control collection <c>0xFF60/0x61</c>.
/// </summary>
/// <param name="Page">The usage page (high 16 bits of a combined usage).</param>
/// <param name="Id">The usage ID inside the page (low 16 bits of a combined usage).</param>
public readonly record struct HidUsage(ushort Page, ushort Id)
{
    /// <summary>Splits a combined 32-bit usage (<c>page &lt;&lt; 16 | id</c>) into page and ID.</summary>
    /// <param name="combinedUsage">The combined usage value.</param>
    /// <returns>The usage with page and ID separated.</returns>
    public static HidUsage FromCombined(uint combinedUsage) =>
        new((ushort)(combinedUsage >> 16), (ushort)(combinedUsage & 0xFFFF));

    /// <inheritdoc />
    public override string ToString() => $"0x{Page:X4}/0x{Id:X2}";
}
