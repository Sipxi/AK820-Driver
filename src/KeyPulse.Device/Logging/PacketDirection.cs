namespace KeyPulse.Device.Logging;

/// <summary>Direction of a logged report.</summary>
public enum PacketDirection
{
    /// <summary>Host to device.</summary>
    Sent,

    /// <summary>Device to host.</summary>
    Received,
}
