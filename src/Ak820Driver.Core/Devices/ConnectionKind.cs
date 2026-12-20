namespace Ak820Driver.Core.Devices;

/// <summary>How a keyboard is connected to the host.</summary>
public enum ConnectionKind
{
    /// <summary>Not known yet.</summary>
    Unknown,

    /// <summary>USB cable.</summary>
    Wired,

    /// <summary>2.4 GHz USB dongle.</summary>
    Dongle24G,

    /// <summary>Bluetooth.</summary>
    Bluetooth,
}
