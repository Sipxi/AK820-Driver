namespace Ak820Driver.App.Controls;

/// <summary>The pointer touched a key while painting.</summary>
/// <param name="Position">The key's position in layout order.</param>
/// <param name="StartsStroke">True for the key under the initial click, false for keys reached by dragging.</param>
public sealed record KeyPaintRequest(int Position, bool StartsStroke);
