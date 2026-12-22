using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Screen;
using SkiaSharp;

namespace Ak820Driver.Imaging.Tests;

public sealed class ScreenImageLoaderTests
{
    private const int MaxFrames = 132;

    private static readonly RgbColor Red = new(255, 0, 0);
    private static readonly RgbColor Blue = new(0, 0, 255);
    private static readonly RgbColor Green = new(0, 255, 0);

    [Fact]
    public void Crop_fills_the_screen_with_the_center_of_a_wide_png()
    {
        var image = Load(HalfRedHalfBluePng(width: 256, height: 128), ScreenFit.Crop);

        Assert.False(image.IsAnimated);
        var frame = Assert.Single(image.Frames);
        Assert.Equal(Red, PixelAt(frame, x: 10, y: 0));
        Assert.Equal(Blue, PixelAt(frame, x: 117, y: 127));
    }

    [Fact]
    public void Fit_shows_the_whole_wide_png_between_black_bars()
    {
        var image = Load(HalfRedHalfBluePng(width: 256, height: 128), ScreenFit.Fit);

        var frame = Assert.Single(image.Frames);
        Assert.Equal(RgbColor.Black, PixelAt(frame, x: 10, y: 10));
        Assert.Equal(Red, PixelAt(frame, x: 10, y: 64));
        Assert.Equal(Blue, PixelAt(frame, x: 117, y: 64));
        Assert.Equal(RgbColor.Black, PixelAt(frame, x: 117, y: 117));
    }

    [Fact]
    public void A_gif_keeps_its_frames_and_delays()
    {
        var gif = new TestGifBuilder(4, 4).AddFrame(TestGifBuilder.Red, delayHundredths: 50).AddFrame(TestGifBuilder.Blue, delayHundredths: 20).Build();

        var image = Load(gif, ScreenFit.Crop);

        Assert.True(image.IsAnimated);
        Assert.Equal(2, image.Frames.Count);
        Assert.Equal(Red, PixelAt(image.Frames[0], 64, 64));
        Assert.Equal(Blue, PixelAt(image.Frames[1], 64, 64));
        Assert.Equal([TimeSpan.FromMilliseconds(500), TimeSpan.FromMilliseconds(200)], image.Frames.Select(frame => frame.Delay));
        Assert.Equal(TimeSpan.FromMilliseconds(700), image.LoopDuration);
    }

    [Fact]
    public void A_gif_frame_that_paints_only_a_corner_is_drawn_over_the_frame_before()
    {
        var gif = new TestGifBuilder(4, 4)
            .AddFrame(TestGifBuilder.Red, delayHundredths: 10)
            .AddFrame(0, 0, 2, 2, [TestGifBuilder.Green, TestGifBuilder.Green, TestGifBuilder.Green, TestGifBuilder.Green], delayHundredths: 10)
            .Build();

        var image = Load(gif, ScreenFit.Crop);

        Assert.Equal(Green, PixelAt(image.Frames[1], 0, 0));
        Assert.Equal(Red, PixelAt(image.Frames[1], 127, 127));
    }

    [Fact]
    public void A_gif_with_more_frames_than_the_keyboard_takes_is_thinned()
    {
        var builder = new TestGifBuilder(2, 2);
        for (var frameIndex = 0; frameIndex < 20; frameIndex++)
        {
            builder.AddFrame(frameIndex % 2 == 0 ? TestGifBuilder.Red : TestGifBuilder.Blue, delayHundredths: 5);
        }

        using var stream = new MemoryStream(builder.Build());
        var image = ScreenImageLoader.Load(stream, ScreenFit.Crop, maxFrames: 5, CancellationToken.None);

        Assert.Equal(20, image.SourceFrameCount);
        Assert.Equal(5, image.Frames.Count);
        Assert.Equal(TimeSpan.FromSeconds(1), image.LoopDuration);
    }

    [Fact]
    public void A_file_that_is_not_a_picture_is_refused()
    {
        Assert.Throws<UnsupportedImageException>(() => Load("not a picture at all"u8.ToArray(), ScreenFit.Crop));
    }

    private static PreparedScreenImage Load(byte[] file, ScreenFit fit)
    {
        using var stream = new MemoryStream(file);
        return ScreenImageLoader.Load(stream, fit, MaxFrames, CancellationToken.None);
    }

    private static RgbColor PixelAt(ScreenFrame frame, int x, int y) => frame.Pixels[y * ScreenGeometry.Width + x];

    private static byte[] HalfRedHalfBluePng(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            using var redPaint = new SKPaint { Color = SKColors.Red };
            using var bluePaint = new SKPaint { Color = SKColors.Blue };
            canvas.DrawRect(0, 0, width / 2f, height, redPaint);
            canvas.DrawRect(width / 2f, 0, width / 2f, height, bluePaint);
        }

        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
