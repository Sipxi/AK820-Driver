using Ak820Driver.Core.Layouts;

namespace Ak820Driver.Effects.Live;

/// <summary>A row of keys used as a horizontal bar.</summary>
/// <param name="positions">Key positions from the empty to the full end.</param>
internal sealed class KeyBar(IReadOnlyList<int> positions)
{
    public IReadOnlyList<int> Positions { get; } = positions;

    /// <summary>Finds keys by their layout names.</summary>
    /// <exception cref="ArgumentException">The layout lacks one of the keys.</exception>
    public static KeyBar FromNames(KeyboardLayout layout, IEnumerable<string> keyNames) =>
        new(keyNames.Select(name => layout.IndexOf(name) is var position and >= 0
            ? position
            : throw new ArgumentException($"The layout has no key \"{name}\".", nameof(keyNames))).ToArray());

    /// <summary>How strongly one key of the bar is lit, 0..1; the key at the edge is lit partly.</summary>
    public double FillOf(int index, double level) => Math.Clamp(Math.Clamp(level, 0, 1) * Positions.Count - index, 0, 1);

    /// <summary>Where a key sits along the bar, 0..1.</summary>
    public double PlaceOf(int index) => Positions.Count > 1 ? index / (Positions.Count - 1.0) : 0;
}
