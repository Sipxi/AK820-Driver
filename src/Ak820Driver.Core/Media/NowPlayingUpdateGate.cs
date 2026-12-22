namespace Ak820Driver.Core.Media;

/// <summary>
/// Decides when the keyboard screen gets a new Now Playing picture. Every update is a write to the
/// keyboard's flash, so a track must play for <see cref="MinimumPlayTime"/> first (skipped tracks never
/// count), the same track is never sent twice in a row, and updates are at least
/// <see cref="MinimumInterval"/> apart. A track that has to wait for the interval goes out once it ends.
/// </summary>
public sealed class NowPlayingUpdateGate
{
    /// <summary>How long a track must play before it is shown.</summary>
    public static readonly TimeSpan MinimumPlayTime = TimeSpan.FromSeconds(5);

    private (string Title, string Artist)? candidate;
    private DateTimeOffset candidateSince;
    private (string Title, string Artist)? lastSent;
    private DateTimeOffset? lastSentAt;

    /// <summary>Creates the gate.</summary>
    /// <param name="minimumInterval">Shortest time between two updates.</param>
    public NowPlayingUpdateGate(TimeSpan minimumInterval)
    {
        MinimumInterval = minimumInterval;
    }

    /// <summary>Shortest time between two updates. Can change at any time.</summary>
    public TimeSpan MinimumInterval { get; set; }

    /// <summary>Looks at what plays now.</summary>
    /// <param name="track">The current track, or null when nothing plays.</param>
    /// <param name="now">The current time.</param>
    /// <returns>True when this track should be sent now. The caller sends it, or calls <see cref="Forget"/> if it could not.</returns>
    public bool ShouldSend(MediaTrack? track, DateTimeOffset now)
    {
        if (track is not { IsPlaying: true })
        {
            candidate = null;
            return false;
        }

        if (candidate != track.Identity)
        {
            candidate = track.Identity;
            candidateSince = now;
        }

        if (candidate == lastSent || now - candidateSince < MinimumPlayTime || now - lastSentAt < MinimumInterval)
        {
            return false;
        }

        lastSent = candidate;
        lastSentAt = now;
        return true;
    }

    /// <summary>Forgets the last sent track, so it is sent again; for a failed upload.</summary>
    public void Forget() => lastSent = null;
}
