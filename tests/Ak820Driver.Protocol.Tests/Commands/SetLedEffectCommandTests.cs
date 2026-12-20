using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Tests.Commands;

public sealed class SetLedEffectCommandTests
{
    [Fact]
    public void Request_is_a_single_frame_with_the_encoded_effect()
    {
        var effect = LedEffectCodec.Decode(Convert.FromHexString("00FF4D00000000000006060000000000"));

        var frames = RequestFrameEncoder.Encode(SetLedEffectCommand.Request(effect), reportLength: 64);

        var frame = Assert.Single(frames);
        Assert.Equal(Convert.FromHexString("AA23100000000100"), frame[..8]);
        Assert.Equal(Convert.FromHexString("00FF4D00" + "FF000000" + "00060600" + "0000AA55"), frame[8..24]);
        Assert.All(frame[24..], value => Assert.Equal(0, value));
    }
}
