namespace Ak820Driver.Core.Devices;

/// <summary>A product ID we have evidence for, with where that evidence came from.</summary>
/// <param name="ProductId">USB product ID.</param>
/// <param name="Name">Human-readable name.</param>
/// <param name="Connection">Connection type this product ID belongs to.</param>
/// <param name="Evidence">Source tag as used in docs/RESEARCH_NOTES.md: [OBS], [JS], [EXT].</param>
public sealed record KnownProduct(ushort ProductId, string Name, ConnectionKind Connection, string Evidence);
