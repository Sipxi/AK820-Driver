using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Protocol.Screen;

/// <summary>One picture for the keyboard screen, row by row from the top left, and how long it stays.</summary>
/// <param name="Pixels">Exactly <see cref="ScreenGeometry.PixelCount"/> colors.</param>
/// <param name="Delay">Time until the next frame; ignored for the last frame and for still images.</param>
public sealed record ScreenFrame(IReadOnlyList<RgbColor> Pixels, TimeSpan Delay);
