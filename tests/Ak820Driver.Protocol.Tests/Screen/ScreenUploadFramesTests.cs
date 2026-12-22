using Ak820Driver.Protocol.Screen;

namespace Ak820Driver.Protocol.Tests.Screen;

public sealed class ScreenUploadFramesTests
{
    [Fact]
    public void Still_image_takes_nine_reports_with_index_count_and_trailer()
    {
        var content = Enumerable.Range(0, 256 + 32768).Select(index => (byte)index).ToArray();

        var reports = ScreenUploadFrames.Encode(content);

        Assert.Equal(9, reports.Count);
        Assert.All(reports, report => Assert.Equal(4104, report.Length));
        Assert.Equal(Convert.FromHexString("AA50000009005006"), reports[0][..8]);
        Assert.Equal(Convert.FromHexString("AA50080009005006"), reports[8][..8]);
        Assert.Equal(content[..4096], reports[0][8..]);
        Assert.Equal(content[(8 * 4096)..], reports[8][8..264]);
        Assert.All(reports[8][264..], value => Assert.Equal(0, value));
    }

    [Fact]
    public void Report_index_and_count_are_little_endian()
    {
        var reports = ScreenUploadFrames.Encode(new byte[300 * 4096]);

        Assert.Equal(Convert.FromHexString("AA502B012C015006"), reports[299][..8]);
    }

    [Fact]
    public void Test_pattern_has_red_top_left_white_bottom_right_and_a_black_arrow()
    {
        var pixels = ScreenTestPattern.Create().Pixels;

        Assert.Equal(new Core.Lighting.RgbColor(255, 0, 0), pixels[0]);
        Assert.Equal(new Core.Lighting.RgbColor(0, 255, 0), pixels[127]);
        Assert.Equal(new Core.Lighting.RgbColor(0, 0, 255), pixels[127 * 128]);
        Assert.Equal(new Core.Lighting.RgbColor(255, 255, 255), pixels[128 * 128 - 1]);
        Assert.Equal(new Core.Lighting.RgbColor(0, 0, 0), pixels[80 * 128 + 64]);
    }

    [Theory]
    [InlineData(1, 9)]
    [InlineData(8, 65)]
    [InlineData(132, 1057)]
    public void Report_count_matches_the_encoded_upload(int frameCount, int expectedReports)
    {
        var contentLength = ScreenAnimationEncoder.HeaderLength + frameCount * ScreenAnimationEncoder.FrameLength;

        Assert.Equal(expectedReports, ScreenUploadFrames.CountReports(contentLength));
    }
}
