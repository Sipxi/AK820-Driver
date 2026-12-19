namespace KeyPulse.Device.Commands;

/// <summary>How long to wait for each response and how often to resend (RESEARCH_NOTES §3).</summary>
/// <param name="Timeout">Wait per attempt.</param>
/// <param name="MaxRetries">Resends after the first attempt.</param>
public sealed record ResponsePolicy(TimeSpan Timeout, int MaxRetries)
{
    /// <summary>The official driver's default: 500 ms, 3 retries.</summary>
    public static ResponsePolicy Default { get; } = new(TimeSpan.FromMilliseconds(500), 3);

    /// <summary>The official driver's timeout for devices reporting frame version 1: 2 s, 3 retries.</summary>
    public static ResponsePolicy Slow { get; } = new(TimeSpan.FromSeconds(2), 3);
}
