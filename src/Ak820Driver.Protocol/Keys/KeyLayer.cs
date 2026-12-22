namespace Ak820Driver.Protocol.Keys;

/// <summary>Which key table: the keys alone, or the keys held with Fn.</summary>
public enum KeyLayer
{
    /// <summary>The key table (<c>GET_KEY</c> / <c>SET_KEY</c>).</summary>
    Normal,

    /// <summary>The Fn layer (<c>GET_FN_KEY</c> / <c>SET_FN_KEY</c>).</summary>
    Fn,
}
