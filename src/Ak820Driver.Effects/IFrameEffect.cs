using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Effects;

/// <summary>Renders one frame of colors. Implementations may keep state between frames.</summary>
public interface IFrameEffect
{
    /// <summary>Short name used on the command line and in settings.</summary>
    string Name { get; }

    /// <summary>Renders the next frame.</summary>
    /// <param name="context">Layout, audio and timing for this frame.</param>
    /// <returns>One color per key, in <see cref="EffectFrameContext.Layout"/> order.</returns>
    RgbColor[] Render(EffectFrameContext context);
}
