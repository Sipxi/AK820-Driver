namespace Ak820Driver.Effects.Rendering;

/// <summary>Paces the render loop.</summary>
public interface IFrameClock
{
    /// <summary>Time between frames.</summary>
    TimeSpan Interval { get; }

    /// <summary>Blocks until the next frame is due.</summary>
    /// <param name="cancellationToken">Ends the wait early.</param>
    /// <returns>False when cancelled.</returns>
    bool WaitForNextFrame(CancellationToken cancellationToken);
}
