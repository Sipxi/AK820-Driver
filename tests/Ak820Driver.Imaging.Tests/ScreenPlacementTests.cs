namespace Ak820Driver.Imaging.Tests;

public sealed class ScreenPlacementTests
{
    [Fact]
    public void Crop_takes_the_center_square_of_a_wide_picture()
    {
        var placement = ScreenPlacement.Compute(400, 200, ScreenFit.Crop);

        Assert.Equal(new PixelRectangle(100, 0, 200, 200), placement.Source);
        Assert.Equal(new PixelRectangle(0, 0, 128, 128), placement.Destination);
    }

    [Fact]
    public void Fit_shows_a_wide_picture_whole_with_bars_above_and_below()
    {
        var placement = ScreenPlacement.Compute(400, 200, ScreenFit.Fit);

        Assert.Equal(new PixelRectangle(0, 0, 400, 200), placement.Source);
        Assert.Equal(new PixelRectangle(0, 32, 128, 64), placement.Destination);
    }

    [Fact]
    public void Fit_shows_a_tall_picture_whole_with_bars_left_and_right()
    {
        var placement = ScreenPlacement.Compute(100, 200, ScreenFit.Fit);

        Assert.Equal(new PixelRectangle(32, 0, 64, 128), placement.Destination);
    }

    [Theory]
    [InlineData(32, true)]
    [InlineData(64, true)]
    [InlineData(100, false)]
    [InlineData(1000, false)]
    public void Pixels_stay_sharp_only_when_blown_up_at_least_twice(int side, bool keepsPixelsSharp)
    {
        Assert.Equal(keepsPixelsSharp, ScreenPlacement.Compute(side, side, ScreenFit.Crop).KeepsPixelsSharp);
    }
}
