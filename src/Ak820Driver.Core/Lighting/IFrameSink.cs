namespace Ak820Driver.Core.Lighting;

/// <summary>Delivers a rendered frame to the keyboard, e.g. over the 2.4G per-key stream.</summary>
public interface IFrameSink
{
    /// <summary>Sends one frame. Called from the render thread.</summary>
    /// <param name="colorsInLedOrder">One color per lit LED, in the layout's stream order.</param>
    void Send(IReadOnlyList<RgbColor> colorsInLedOrder);
}
