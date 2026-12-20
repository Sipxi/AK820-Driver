using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Tests.Fakes;

namespace Ak820Driver.Device.Tests.Commands;

public sealed class Dongle24GFrameSinkTests
{
    [Fact]
    public void A_full_frame_goes_out_as_three_stream_chunks()
    {
        var keyboard = new SimulatedKeyboard();

        new Dongle24GFrameSink(new CommandClient(keyboard)).Send(Enumerable.Repeat(new RgbColor(0, 0, 0xFF), 81).ToArray());

        Assert.Equal(3, keyboard.WrittenReports.Count);
        Assert.All(keyboard.WrittenReports, report => Assert.Equal(0x3C, report[1]));
        Assert.Equal([0x00, 0x1F], keyboard.WrittenReports[0][8..10]);
    }
}
