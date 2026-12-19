using System.Text.Json;

namespace KeyPulse.Core.Layouts;

/// <summary>The lit keys of a board, listed in the order the live per-key stream expects them.</summary>
/// <param name="Name">Human-readable board name.</param>
/// <param name="Keys">Lit keys in stream order.</param>
public sealed record KeyboardLayout(string Name, IReadOnlyList<LayoutKey> Keys)
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    /// <summary>Loads a layout file such as <c>layouts/ak820pro-ansi.json</c>.</summary>
    /// <param name="path">The layout file.</param>
    /// <returns>The layout.</returns>
    /// <exception cref="InvalidDataException">The file has no keys.</exception>
    public static KeyboardLayout Load(string path)
    {
        using var file = File.OpenRead(path);
        var layout = JsonSerializer.Deserialize<KeyboardLayout>(file, SerializerOptions);
        if (layout?.Keys is not { Count: > 0 })
        {
            throw new InvalidDataException($"Layout has no keys: {path}");
        }

        return layout;
    }
}
