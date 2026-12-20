using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Protocol.Tests.Commands;

public sealed class MacroStorageTests
{
    [Fact]
    public void Empty_index_has_no_slots()
    {
        Assert.Empty(MacroStorage.ParseIndex(new byte[MacroStorage.IndexLength]));
    }

    [Fact]
    public void Occupied_slots_are_returned_with_their_offsets()
    {
        var index = new byte[MacroStorage.IndexLength];
        index[0] = 0x90;
        index[1] = 0x01;
        index[7 * 4] = 0xA8;
        index[7 * 4 + 1] = 0x01;

        var slots = MacroStorage.ParseIndex(index);

        Assert.Equal([new MacroSlot(0, 400), new MacroSlot(7, 424)], slots);
    }

    [Fact]
    public void Action_count_is_stored_doubled()
    {
        Assert.Equal(6, MacroStorage.ReadActionCount([12, 0, 0, 0]));
    }

    [Fact]
    public void Region_request_carries_the_start_address()
    {
        var region = new MemoryRegion("macro-0-header", Opcode.GetMacro, 4, Address: 400);

        var request = region.ToRequest();

        Assert.Equal(Opcode.GetMacro, request.Opcode);
        Assert.Equal(4, request.ContentSize);
        Assert.Equal(400, request.AddressStart);
    }
}
