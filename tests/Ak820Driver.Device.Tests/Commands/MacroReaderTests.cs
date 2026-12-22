using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Tests.Fakes;
using Ak820Driver.Protocol;
using Ak820Driver.Protocol.Macros;

namespace Ak820Driver.Device.Tests.Commands;

public sealed class MacroReaderTests
{
    [Fact]
    public async Task The_macro_read_from_the_keyboard_comes_back_with_its_six_steps()
    {
        var memory = new byte[912];
        BitConverter.GetBytes(400u).CopyTo(memory, 0);
        Convert.FromHexString("0C000000550014B038001AB0140008B01E00143021001A3000000830").CopyTo(memory, 400);
        var keyboard = new SimulatedKeyboard().WithMemory((byte)Opcode.GetMacro, memory);

        var macros = await new MacroReader(new KeyboardQueries(new CommandClient(keyboard))).ReadAsync(CancellationToken.None);

        var macro = Assert.Single(macros);
        Assert.Equal(0, macro.Id);
        Assert.Equal(6, macro.Actions.Count);
        Assert.Equal(new MacroAction(MacroActionKind.Keyboard, 0x1A, IsPress: true, 56), macro.Actions[1]);
    }

    [Fact]
    public async Task An_index_pointing_outside_the_storage_is_refused()
    {
        var memory = new byte[912];
        BitConverter.GetBytes(5000u).CopyTo(memory, 0);
        var keyboard = new SimulatedKeyboard().WithMemory((byte)Opcode.GetMacro, memory);

        await Assert.ThrowsAsync<InvalidDataException>(() => new MacroReader(new KeyboardQueries(new CommandClient(keyboard))).ReadAsync(CancellationToken.None));
    }
}
