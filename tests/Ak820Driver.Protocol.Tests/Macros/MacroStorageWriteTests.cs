using Ak820Driver.Protocol.Framing;
using Ak820Driver.Protocol.Macros;

namespace Ak820Driver.Protocol.Tests.Macros;

public sealed class MacroStorageWriteTests
{
    private static readonly byte[] QweActions = Convert.FromHexString("550014B038001AB0140008B01E00143021001A3000000830");

    [Fact]
    public void The_index_goes_first_without_the_last_packet_flag_then_the_blocks_with_it()
    {
        var storage = MacroStorageCodec.Encode([new Macro(0, MacroStorageCodec.DecodeActions(QweActions))]);

        var requests = MacroStorageWrite.Requests(storage);
        var indexFrames = RequestFrameEncoder.Encode(requests[0], reportLength: 64);
        var blockFrames = RequestFrameEncoder.Encode(requests[1], reportLength: 64);

        Assert.Equal(8, indexFrames.Count);
        Assert.Equal(Convert.FromHexString("AA25380000000000"), indexFrames[0][..8]);
        Assert.Equal(Convert.FromHexString("90010000"), indexFrames[0][8..12]);
        Assert.Equal(Convert.FromHexString("AA25088801000000"), indexFrames[7][..8]);
        var blockFrame = Assert.Single(blockFrames);
        Assert.Equal(Convert.FromHexString("AA251C9001000100"), blockFrame[..8]);
        Assert.Equal(Convert.FromHexString("0C000000").Concat(QweActions), blockFrame[8..36]);
    }

    [Fact]
    public void Without_macros_only_the_empty_index_is_written()
    {
        var requests = MacroStorageWrite.Requests(MacroStorageCodec.Encode([]));

        var request = Assert.Single(requests);
        Assert.All(request.Payload.ToArray(), value => Assert.Equal(0, value));
    }
}
