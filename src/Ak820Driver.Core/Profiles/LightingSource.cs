using System.Text.Json.Serialization;

namespace Ak820Driver.Core.Profiles;

/// <summary>What lights the keys.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LightingSource>))]
public enum LightingSource
{
    /// <summary>The keyboard's own stored lighting; the app streams nothing.</summary>
    Keyboard,

    /// <summary>Music mode.</summary>
    Music,

    /// <summary>A live mode.</summary>
    Live,
}
