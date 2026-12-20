namespace Ak820Driver.Protocol.Commands;

/// <summary>An occupied macro slot.</summary>
/// <param name="SlotId">Slot number, 0–99.</param>
/// <param name="BlockOffset">Offset of the macro block inside macro storage.</param>
public sealed record MacroSlot(int SlotId, uint BlockOffset);
