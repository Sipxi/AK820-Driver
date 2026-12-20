namespace Ak820Driver.Core.Layouts;

/// <summary>Layouts built into the app (embedded from the <c>layouts</c> folder).</summary>
public static class KnownLayouts
{
    private static readonly Lazy<KeyboardLayout> Ak820ProAnsiLayout = new(() => LoadEmbedded("Ak820Driver.Layouts.ak820pro-ansi.json"));

    /// <summary>AJAZZ AK820 Pro, ANSI, 81 lit keys in live stream order (verified).</summary>
    public static KeyboardLayout Ak820ProAnsi => Ak820ProAnsiLayout.Value;

    private static KeyboardLayout LoadEmbedded(string resourceName)
    {
        using var stream = typeof(KnownLayouts).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded layout missing: {resourceName}");
        return KeyboardLayout.Load(stream, resourceName);
    }
}
