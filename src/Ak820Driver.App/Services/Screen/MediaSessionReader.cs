using System.Runtime.InteropServices;
using Ak820Driver.Core.Media;
using Windows.Media.Control;

namespace Ak820Driver.App.Services.Screen;

/// <summary>
/// Reads what Windows shows in its media overlay (Spotify, browsers, most players) through the
/// system media session. Reads only; never controls playback.
/// </summary>
public sealed class MediaSessionReader
{
    private GlobalSystemMediaTransportControlsSessionManager? manager;

    /// <summary>The current track, or null when no player reports one.</summary>
    public async Task<MediaTrack?> ReadTrackAsync() =>
        (await ReadAsync(withCover: false))?.Track;

    /// <summary>The current track with its cover picture, if the player gives one.</summary>
    public Task<MediaSnapshot?> ReadWithCoverAsync() => ReadAsync(withCover: true);

    private async Task<MediaSnapshot?> ReadAsync(bool withCover)
    {
        try
        {
            manager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            if (manager.GetCurrentSession() is not { } session)
            {
                return null;
            }

            var properties = await session.TryGetMediaPropertiesAsync();
            if (string.IsNullOrWhiteSpace(properties.Title))
            {
                return null;
            }

            var isPlaying = session.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            var track = new MediaTrack(properties.Title.Trim(), properties.Artist?.Trim() ?? string.Empty, isPlaying);
            var cover = withCover && properties.Thumbnail is { } thumbnail ? await ReadCoverAsync(thumbnail) : null;
            return new MediaSnapshot(track, cover);
        }
        catch (Exception exception) when (exception is COMException or InvalidOperationException or UnauthorizedAccessException)
        {
            AppLog.Write($"Media session could not be read: {exception.Message}");
            manager = null;
            return null;
        }
    }

    private static async Task<byte[]?> ReadCoverAsync(Windows.Storage.Streams.IRandomAccessStreamReference thumbnail)
    {
        using var source = await thumbnail.OpenReadAsync();
        using var stream = source.AsStreamForRead();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        return copy.Length > 0 ? copy.ToArray() : null;
    }
}

/// <summary>A track and its cover.</summary>
/// <param name="Track">The track.</param>
/// <param name="Cover">The encoded cover picture, or null.</param>
public sealed record MediaSnapshot(MediaTrack Track, byte[]? Cover);
