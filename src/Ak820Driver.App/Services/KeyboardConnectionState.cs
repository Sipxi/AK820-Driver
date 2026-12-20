namespace Ak820Driver.App.Services;

public enum KeyboardConnectionState
{
    /// <summary>Nothing suitable is attached yet.</summary>
    Searching,

    /// <summary>The dongle is attached but the keyboard does not answer (off or asleep).</summary>
    Asleep,

    /// <summary>Connected through the dongle; live lighting works.</summary>
    Connected,

    /// <summary>Only the USB cable is attached; live lighting needs the dongle for now.</summary>
    WiredOnly,

    /// <summary>A keyboard answered but is not a verified model.</summary>
    Unsupported,
}
