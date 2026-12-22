using Ak820Driver.Protocol;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Macros;

namespace Ak820Driver.Device.Commands;

/// <summary>Reads every stored macro like the driver does: the index, then each block's header and steps.</summary>
public sealed class MacroReader(KeyboardQueries queries)
{
    /// <summary>Highest offset a block can start at: index plus the block space.</summary>
    private const int MaxBlockOffset = MacroStorage.IndexLength + MacroStorageCodec.DefaultBlockSpace;

    private const int MaxStepsPerMacro = MacroStorageCodec.DefaultBlockSpace / MacroAction.Length;

    /// <summary>Reads the macros.</summary>
    /// <param name="cancellationToken">Cancels between reads.</param>
    /// <returns>The macros with at least one step, by id.</returns>
    /// <exception cref="InvalidDataException">The index or a header points outside the macro storage.</exception>
    public async Task<IReadOnlyList<Macro>> ReadAsync(CancellationToken cancellationToken)
    {
        var index = await queries.ReadRegionAsync(KeyboardMemoryRegions.MacroIndex, ResponsePolicy.Default, cancellationToken).ConfigureAwait(false);
        var macros = new List<Macro>();
        foreach (var slot in MacroStorage.ParseIndex(index))
        {
            if (slot.BlockOffset < MacroStorage.IndexLength || slot.BlockOffset >= MaxBlockOffset)
            {
                throw new InvalidDataException($"Macro {slot.SlotId} starts at {slot.BlockOffset}, outside the macro storage.");
            }

            var offset = (int)slot.BlockOffset;
            var header = await ReadAsync($"macro-{slot.SlotId}-header", offset, MacroStorage.HeaderLength, cancellationToken).ConfigureAwait(false);
            var stepCount = MacroStorage.ReadActionCount(header);
            if (stepCount > MaxStepsPerMacro)
            {
                throw new InvalidDataException($"Macro {slot.SlotId} claims {stepCount} steps; the storage holds at most {MaxStepsPerMacro}.");
            }

            var steps = stepCount == 0
                ? []
                : MacroStorageCodec.DecodeActions(await ReadAsync($"macro-{slot.SlotId}-actions", offset + MacroStorage.HeaderLength, stepCount * MacroAction.Length, cancellationToken).ConfigureAwait(false));
            macros.Add(new Macro(slot.SlotId, steps));
        }

        return macros;
    }

    private Task<byte[]> ReadAsync(string name, int address, int length, CancellationToken cancellationToken) =>
        queries.ReadRegionAsync(new MemoryRegion(name, Opcode.GetMacro, length, address), ResponsePolicy.Default, cancellationToken);
}
