using Ak820Driver.Core.Layouts;
using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Keys;
using Ak820Driver.Protocol.Macros;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// The macro test commands: <c>macros add-test</c> stores a macro that types "hi" in a free slot,
/// <c>keys bind-macro</c> puts a macro on a key with a repeat mode, and <c>macros restore</c> writes the
/// macros of a backup file back. Each takes a full backup first.
/// </summary>
internal sealed class MacrosTestCommands(ControlCollectionLocator locator, BackupStore store, KeyboardLayout layout)
{
    private const int StepDelayMilliseconds = 20;
    private const int HidH = 0x0B;
    private const int HidI = 0x0C;

    public Task<int> AddTestMacroAsync(int slot, ConnectionTarget target, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken) =>
        MacroSession.RunAsync(locator, store, target, current =>
        {
            if (current.Any(macro => macro.Id == slot))
            {
                throw new InvalidOperationException($"Slot {slot} already holds a macro. Nothing written.");
            }

            MacroAction[] typeHi =
            [
                new(MacroActionKind.Keyboard, HidH, true, StepDelayMilliseconds),
                new(MacroActionKind.Keyboard, HidH, false, StepDelayMilliseconds),
                new(MacroActionKind.Keyboard, HidI, true, StepDelayMilliseconds),
                new(MacroActionKind.Keyboard, HidI, false, 0),
            ];
            output.WriteLine($"Adding macro {slot}: types \"hi\". Keeping {current.Count} existing macro(s).");
            return [.. current, new Macro(slot, typeHi)];
        }, packetLog, output, cancellationToken);

    public Task<int> BindMacroAsync(
        string keyName, KeyLayer layer, int macroId, int mode, int count, ConnectionTarget target, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        if (layout.Keys.FirstOrDefault(key => string.Equals(key.Name, keyName, StringComparison.OrdinalIgnoreCase)) is not { } key)
        {
            output.WriteLine($"Unknown key '{keyName}'. Use the names 'ak820 keys show' prints.");
            return Task.FromResult(2);
        }

        var action = new KeyAction((byte)KeyActionPage.Macro, (byte)macroId, (byte)mode, (byte)count);
        return KeyTableSession.RunAsync(locator, store, target, layer, current =>
        {
            output.WriteLine($"{(layer == KeyLayer.Fn ? "Fn+" : string.Empty)}{key.Name}: -> macro {macroId}, mode {mode}, count {count}");
            return KeyAction.WithSlot(current, key.LedIndex, action);
        }, packetLog, output, cancellationToken);
    }

    public Task<int> RestoreMacrosAsync(string backupPath, ConnectionTarget target, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        IReadOnlyList<Macro> saved;
        try
        {
            saved = MacrosFromBackup(BackupStore.Load(backupPath));
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or FormatException or System.Text.Json.JsonException or UnauthorizedAccessException)
        {
            output.WriteLine($"Could not read the macros from {backupPath}: {exception.Message}");
            return Task.FromResult(1);
        }

        return MacroSession.RunAsync(locator, store, target, current =>
        {
            output.WriteLine($"Restoring {saved.Count} macro(s) from {Path.GetFileName(backupPath)}; the keyboard holds {current.Count} now.");
            return saved;
        }, packetLog, output, cancellationToken);
    }

    private static IReadOnlyList<Macro> MacrosFromBackup(KeyboardBackup backup)
    {
        byte[] Bytes(string name) =>
            Convert.FromHexString(backup.Regions.Single(region => region.Name == name).DataHex.Replace(" ", string.Empty, StringComparison.Ordinal));

        return MacroStorage.ParseIndex(Bytes(KeyboardMemoryRegions.MacroIndex.Name))
            .Select(slot => new Macro(
                slot.SlotId,
                backup.Regions.Any(region => region.Name == $"macro-{slot.SlotId}-actions")
                    ? MacroStorageCodec.DecodeActions(Bytes($"macro-{slot.SlotId}-actions"))
                    : []))
            .ToArray();
    }
}
