namespace Ak820Driver.App.Services;

public enum KeyboardConnectionState
{
    /// <summary>Nothing suitable is attached yet.</summary>
    Searching,

    /// <summary>The dongle is attached but the keyboard does not answer (off or asleep).</summary>
    Asleep,

    /// <summary>Connected by cable or through the dongle; live lighting works.</summary>
    Connected,

    /// <summary>A keyboard answered but is not a verified model.</summary>
    Unsupported,
}
