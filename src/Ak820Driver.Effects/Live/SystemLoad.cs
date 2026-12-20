namespace Ak820Driver.Effects.Live;

/// <summary>How busy the PC is; every value is 0..1.</summary>
/// <param name="Processor">CPU load.</param>
/// <param name="Memory">Share of memory in use.</param>
/// <param name="Graphics">GPU load, or null when Windows does not report it.</param>
public sealed record SystemLoad(double Processor, double Memory, double? Graphics)
{
    /// <summary>Nothing measured yet.</summary>
    public static SystemLoad Idle { get; } = new(0, 0, null);
}
