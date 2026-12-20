using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Commands;

/// <summary>
/// Builds <c>SET_TFT_SCREEN_PAGE</c> (0x52) with a one-byte page number, like the official driver's
/// <c>setTftScreenPage</c>. Only page 0, which the driver's "jump to screen home page" button sends, is
/// offered: other page numbers are unknown.
/// </summary>
public static class SetScreenPageCommand
{
    private const byte HomePageNumber = 0;

    /// <summary>The request that shows the screen home page.</summary>
    /// <returns>The transfer request.</returns>
    public static TransferRequest HomePage() =>
        new(Opcode.SetTftScreenPage, 1) { Payload = new[] { HomePageNumber } };
}
