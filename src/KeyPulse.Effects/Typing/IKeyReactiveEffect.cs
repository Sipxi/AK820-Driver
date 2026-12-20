namespace KeyPulse.Effects.Typing;

/// <summary>An effect that reacts to keys being pressed.</summary>
public interface IKeyReactiveEffect : IFrameEffect
{
    /// <summary>Records a key press. Safe to call from any thread; applied on the next rendered frame.</summary>
    /// <param name="layoutPosition">The pressed key's position in layout order.</param>
    void OnKeyPressed(int layoutPosition);
}
