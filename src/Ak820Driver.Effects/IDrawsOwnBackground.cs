namespace Ak820Driver.Effects;

/// <summary>
/// Marks an effect that blends the background glow itself (see <see cref="EffectFrameContext.BackgroundGlow"/>),
/// so the render loop does not add it on top.
/// </summary>
public interface IDrawsOwnBackground;
