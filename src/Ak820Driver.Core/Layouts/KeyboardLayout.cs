using System.Text.Json;

namespace Ak820Driver.Core.Layouts;

/// <summary>The lit keys of a board, listed in the order the live per-key stream expects them.</summary>
/// <param name="Name">Human-readable board name.</param>
/// <param name="Keys">Lit keys in stream order.</param>
/// <param name="Screen">Where the built-in screen sits, in key units, or null when the board has none.</param>
public sealed record KeyboardLayout(string Name, IReadOnlyList<LayoutKey> Keys, LayoutArea? Screen = null)
{
    /// <summary>Width of the whole board in key units.</summary>
    public double Width => Math.Max(Keys.Max(key => key.X + key.Width), Screen is { } screen ? screen.X + screen.Width : 0);

    /// <summary>Height of the whole board in key units.</summary>
    public double Height => Keys.Max(key => key.Y + 1);

    private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    /// <summary>Position of a key in stream order, matched by name ignoring case.</summary>
    /// <param name="keyName">Key label, e.g. "Esc" or "↑".</param>
    /// <returns>The position, or -1 when the layout has no such key.</returns>
    public int IndexOf(string keyName)
    {
        for (var position = 0; position < Keys.Count; position++)
        {
            if (string.Equals(Keys[position].Name, keyName, StringComparison.OrdinalIgnoreCase))
            {
                return position;
            }
        }

        return -1;
    }

    /// <summary>Position of the key that sends a HID usage.</summary>
    /// <param name="hidUsage">HID keyboard usage.</param>
    /// <returns>The position in stream order, or -1.</returns>
    public int IndexOfHidUsage(int hidUsage)
    {
        for (var position = 0; position < Keys.Count; position++)
        {
            if (Keys[position].HidUsage == hidUsage)
            {
                return position;
            }
        }

        return -1;
    }

    /// <summary>Loads a layout file such as <c>layouts/ak820pro-ansi.json</c>.</summary>
    /// <param name="path">The layout file.</param>
    /// <returns>The layout.</returns>
    /// <exception cref="InvalidDataException">The file has no keys.</exception>
    public static KeyboardLayout Load(string path)
    {
        using var file = File.OpenRead(path);
        return Load(file, path);
    }

    /// <summary>Reads a layout from JSON.</summary>
    /// <param name="json">The layout JSON.</param>
    /// <param name="sourceName">Where it came from, for error messages.</param>
    /// <returns>The layout.</returns>
    /// <exception cref="InvalidDataException">The JSON has no keys.</exception>
    public static KeyboardLayout Load(Stream json, string sourceName)
    {
        var layout = JsonSerializer.Deserialize<KeyboardLayout>(json, SerializerOptions);
        if (layout?.Keys is not { Count: > 0 })
        {
            throw new InvalidDataException($"Layout has no keys: {sourceName}");
        }

        return layout;
    }
}
