namespace Ak820Driver.Core.Media;

/// <summary>What a media player reports as playing.</summary>
/// <param name="Title">Track title.</param>
/// <param name="Artist">Artist; empty when the player gives none.</param>
/// <param name="IsPlaying">False when paused or stopped.</param>
public sealed record MediaTrack(string Title, string Artist, bool IsPlaying)
{
    /// <summary>Title and artist, which tell one track from another. Pausing does not make a new track.</summary>
    public (string Title, string Artist) Identity => (Title, Artist);
}
