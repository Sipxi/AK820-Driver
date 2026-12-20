using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Tests.Commands;

public sealed class CustomLedDataCodecTests
{
    [Fact]
    public void Each_slot_starts_with_its_led_index()
    {
        var colors = new RgbColor[CustomLedDataCodec.SlotCount];
        colors[0] = new RgbColor(0xFF, 0x00, 0x00);
        colors[106] = new RgbColor(0x00, 0x80, 0xFF);

        var payload = CustomLedDataCodec.Encode(colors);

        Assert.Equal(512, payload.Length);
        Assert.Equal([0x00, 0xFF, 0x00, 0x00], payload[..4]);
        Assert.Equal([0x01, 0x00, 0x00, 0x00], payload[4..8]);
        Assert.Equal([106, 0x00, 0x80, 0xFF], payload[(106 * 4)..(106 * 4 + 4)]);
        Assert.Equal([127, 0, 0, 0], payload[^4..]);
    }

    [Fact]
    public void Decode_reverses_encode()
    {
        var colors = Enumerable.Range(0, CustomLedDataCodec.SlotCount).Select(index => new RgbColor((byte)index, 2, 3)).ToArray();

        Assert.Equal(colors, CustomLedDataCodec.Decode(CustomLedDataCodec.Encode(colors)));
    }

    [Fact]
    public void Backup_bytes_of_an_all_black_board_decode_to_black()
    {
        var backup = Enumerable.Range(0, CustomLedDataCodec.SlotCount).SelectMany(index => new byte[] { (byte)index, 0, 0, 0 }).ToArray();

        Assert.All(CustomLedDataCodec.Decode(backup), color => Assert.Equal(RgbColor.Black, color));
    }

    [Fact]
    public void Write_request_is_ten_frames_with_the_last_flag_on_the_final_one()
    {
        var frames = RequestFrameEncoder.Encode(CustomLedDataCodec.WriteRequest([]), reportLength: 64);

        Assert.Equal(10, frames.Count);
        Assert.All(frames, frame => Assert.Equal(0x24, frame[1]));
        Assert.Equal(Convert.FromHexString("AA2408F801000100"), frames[^1][..8]);
    }
}
