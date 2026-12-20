using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Tests.Framing;

public sealed class RequestFrameEncoderTests
{
    private const int ReportLength = 64;

    [Fact]
    public void Device_info_request_is_a_single_frame_with_the_last_packet_flag()
    {
        var frames = RequestFrameEncoder.Encode(GetDeviceInfoCommand.Request, ReportLength);

        var frame = Assert.Single(frames);
        Assert.Equal(ReportLength, frame.Length);
        Assert.Equal(new byte[] { 0xAA, 0x10, 0x30, 0x00, 0x00, 0x00, 0x01, 0x00 }, frame[..8]);
        Assert.All(frame[8..], value => Assert.Equal(0, value));
    }

    [Fact]
    public void Large_transfer_is_split_into_56_byte_chunks_with_running_addresses()
    {
        var payload = Enumerable.Range(0, 120).Select(value => (byte)value).ToArray();
        var request = new TransferRequest(Opcode.SetCustomLedData, payload.Length) { Payload = payload };

        var frames = RequestFrameEncoder.Encode(request, ReportLength);

        Assert.Equal(3, frames.Count);
        Assert.Equal(new byte[] { 56, 56, 8 }, frames.Select(frame => frame[2]));
        Assert.Equal(new byte[] { 0, 56, 112 }, frames.Select(frame => frame[3]));
        Assert.Equal(new byte[] { 0, 0, 1 }, frames.Select(frame => frame[6]));
        Assert.Equal(payload[56..112], frames[1][8..]);
        Assert.Equal(payload[112..], frames[2][8..16]);
    }

    [Fact]
    public void Address_start_is_little_endian_and_offsets_every_chunk()
    {
        var request = new TransferRequest(Opcode.GetMacro, 60) { AddressStart = 0x0190 };

        var frames = RequestFrameEncoder.Encode(request, ReportLength);

        Assert.Equal(new byte[] { 0x90, 0x01 }, frames[0][3..5]);
        Assert.Equal(new byte[] { 0xC8, 0x01 }, frames[1][3..5]);
    }

    [Fact]
    public void Last_packet_flag_can_be_disabled()
    {
        var request = new TransferRequest(Opcode.SetMacro, 10) { MarksLastPacket = false };

        Assert.Equal(0, RequestFrameEncoder.Encode(request, ReportLength)[0][6]);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(4)]
    public void Report_without_room_for_payload_is_rejected(int reportLength)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RequestFrameEncoder.Encode(GetDeviceInfoCommand.Request, reportLength));
    }
}
