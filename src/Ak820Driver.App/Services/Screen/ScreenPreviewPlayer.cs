using System.Runtime.InteropServices;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Imaging;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Screen;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services.Screen;

/// <summary>
/// Plays a prepared picture the way the keyboard will: 16-bit colors and frame delays rounded to the
/// keyboard's delay unit. Runs on the UI thread.
/// </summary>
public sealed partial class ScreenPreviewPlayer : ObservableObject
{
    private const int BytesPerPixel = 4;

    private readonly DispatcherTimer timer = new(DispatcherPriority.Render);
    private IReadOnlyList<(Bitmap Bitmap, TimeSpan Delay)> frames = [];
    private int frameIndex;

    [ObservableProperty]
    private Bitmap? currentFrame;

    public ScreenPreviewPlayer() => timer.Tick += (_, _) => ShowNextFrame();

    /// <summary>Starts showing a picture, or clears the preview when given null.</summary>
    /// <param name="image">The picture.</param>
    public void Show(PreparedScreenImage? image)
    {
        timer.Stop();
        var oldFrames = frames;
        frames = image is null ? [] : BuildFrames(image);
        frameIndex = 0;
        CurrentFrame = frames.Count > 0 ? frames[0].Bitmap : null;
        DisposeFrames(oldFrames);
        if (frames.Count > 1)
        {
            timer.Interval = frames[0].Delay;
            timer.Start();
        }
    }

    private static List<(Bitmap Bitmap, TimeSpan Delay)> BuildFrames(PreparedScreenImage image)
    {
        var cache = new Dictionary<IReadOnlyList<RgbColor>, Bitmap>(ReferenceEqualityComparer.Instance);
        return image.Frames
            .Select(frame =>
            {
                if (!cache.TryGetValue(frame.Pixels, out var bitmap))
                {
                    bitmap = ToBitmap(frame.Pixels);
                    cache[frame.Pixels] = bitmap;
                }

                return (bitmap, ScreenAnimationEncoder.DelayUnit * ScreenAnimationEncoder.EncodeDelay(frame.Delay));
            })
            .ToList();
    }

    private static Bitmap ToBitmap(IReadOnlyList<RgbColor> pixels)
    {
        var bitmap = new WriteableBitmap(
            new PixelSize(ScreenGeometry.Width, ScreenGeometry.Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using var buffer = bitmap.Lock();
        var row = new byte[ScreenGeometry.Width * BytesPerPixel];
        for (var y = 0; y < ScreenGeometry.Height; y++)
        {
            for (var x = 0; x < ScreenGeometry.Width; x++)
            {
                var shown = Rgb565.Unpack(Rgb565.Pack(pixels[y * ScreenGeometry.Width + x]));
                var offset = x * BytesPerPixel;
                row[offset] = shown.Blue;
                row[offset + 1] = shown.Green;
                row[offset + 2] = shown.Red;
                row[offset + 3] = byte.MaxValue;
            }

            Marshal.Copy(row, 0, buffer.Address + y * buffer.RowBytes, row.Length);
        }

        return bitmap;
    }

    private static void DisposeFrames(IReadOnlyList<(Bitmap Bitmap, TimeSpan Delay)> oldFrames)
    {
        foreach (var bitmap in oldFrames.Select(frame => frame.Bitmap).Distinct())
        {
            bitmap.Dispose();
        }
    }

    private void ShowNextFrame()
    {
        frameIndex = (frameIndex + 1) % frames.Count;
        CurrentFrame = frames[frameIndex].Bitmap;
        timer.Interval = frames[frameIndex].Delay;
    }
}
