using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Screen;
using SkiaSharp;

namespace Ak820Driver.Imaging.Tests;

public sealed class NowPlayingScreenTests
{
    [Fact]
    public void The_cover_fills_the_screen_above_the_text()
    {
        using var cover = new MemoryStream(SolidPng(SKColors.Red, 300, 300));

        var frame = NowPlayingScreen.Render("Song", "Artist", cover);

        Assert.Equal(new RgbColor(255, 0, 0), PixelAt(frame, 64, 10));
        Assert.Equal(TimeSpan.Zero, frame.Delay);
    }

    [Fact]
    public void The_bottom_is_darkened_so_the_text_stays_readable()
    {
        using var cover = new MemoryStream(SolidPng(SKColors.White, 128, 128));

        var frame = NowPlayingScreen.Render(string.Empty, string.Empty, cover);

        Assert.True(PixelAt(frame, 64, 127).Red < 60);
        Assert.Equal(new RgbColor(255, 255, 255), PixelAt(frame, 64, 40));
    }

    [Fact]
    public void Without_a_cover_the_screen_is_not_left_black()
    {
        var frame = NowPlayingScreen.Render("Song", "Artist", cover: null);

        Assert.NotEqual(RgbColor.Black, PixelAt(frame, 64, 5));
    }

    [Fact]
    public void A_cover_that_cannot_be_read_is_left_out()
    {
        using var cover = new MemoryStream("not a picture"u8.ToArray());

        var frame = NowPlayingScreen.Render("Song", "Artist", cover);

        Assert.NotEqual(RgbColor.Black, PixelAt(frame, 64, 5));
    }

    [Fact]
    public void The_title_is_drawn_in_light_text_at_the_bottom()
    {
        var withTitle = NowPlayingScreen.Render("Пять минут", string.Empty, cover: null);
        var without = NowPlayingScreen.Render(string.Empty, string.Empty, cover: null);

        var changedPixels = Enumerable.Range(92 * ScreenGeometry.Width, 18 * ScreenGeometry.Width)
            .Count(index => withTitle.Pixels[index] != without.Pixels[index]);
        Assert.True(changedPixels > 50);
    }

    [Fact]
    public void Long_text_is_cut_with_an_ellipsis()
    {
        var fitted = NowPlayingScreen.FitToWidth("A very long title indeed", 10, text => text.Length);

        Assert.Equal("A very lo…", fitted);
    }

    [Fact]
    public void Short_text_is_left_alone()
    {
        Assert.Equal("Short", NowPlayingScreen.FitToWidth("Short", 10, text => text.Length));
    }

    private static RgbColor PixelAt(ScreenFrame frame, int x, int y) => frame.Pixels[y * ScreenGeometry.Width + x];

    private static byte[] SolidPng(SKColor color, int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(color);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
