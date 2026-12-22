using Ak820Driver.Protocol.Framing;
using Ak820Driver.Protocol.Keys;

namespace Ak820Driver.Protocol.Tests.Keys;

public sealed class KeyTableWriteTests
{
    private const int SpaceSlot = 83;

    [Fact]
    public void The_whole_table_goes_out_as_set_key_in_ten_chunks()
    {
        var table = TableWith(0, 0x02, 0x00, 0x29, 0x00);

        var frames = RequestFrameEncoder.Encode(KeyTableWrite.Request(KeyLayer.Normal, table, table), reportLength: 64);

        Assert.Equal(10, frames.Count);
        Assert.Equal(Convert.FromHexString("AA22380000000000"), frames[0][..8]);
        Assert.Equal(Convert.FromHexString("02002900"), frames[0][8..12]);
        Assert.Equal(Convert.FromHexString("AA2208F801000100"), frames[9][..8]);
    }

    [Fact]
    public void The_fn_layer_goes_out_as_set_fn_key()
    {
        var table = new byte[KeyAction.TableLength];

        var frames = RequestFrameEncoder.Encode(KeyTableWrite.Request(KeyLayer.Fn, table, table), reportLength: 64);

        Assert.Equal(10, frames.Count);
        Assert.All(frames, frame => Assert.Equal(0x26, frame[1]));
    }

    [Fact]
    public void Adding_the_factory_reset_function_is_refused()
    {
        var current = new byte[KeyAction.TableLength];
        var proposed = TableWith(SpaceSlot, 0x0D, 0x00, 0x00, 0x01);

        Assert.Throws<InvalidOperationException>(() => KeyTableWrite.Request(KeyLayer.Fn, current, proposed));
    }

    [Fact]
    public void Keeping_a_factory_reset_that_is_already_there_is_allowed()
    {
        var table = TableWith(SpaceSlot, 0x0D, 0x00, 0x00, 0x01);

        var request = KeyTableWrite.Request(KeyLayer.Fn, table, table);

        Assert.Equal(KeyAction.TableLength, request.ContentSize);
    }

    [Fact]
    public void A_table_of_the_wrong_length_is_refused()
    {
        Assert.Throws<ArgumentException>(() => KeyTableWrite.Request(KeyLayer.Normal, new byte[512], new byte[500]));
    }

    private static byte[] TableWith(int slot, byte page, byte param1, byte param2, byte param3)
    {
        var table = new byte[KeyAction.TableLength];
        table[slot * 4] = page;
        table[slot * 4 + 1] = param1;
        table[slot * 4 + 2] = param2;
        table[slot * 4 + 3] = param3;
        return table;
    }
}
