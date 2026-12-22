using Ak820Driver.Core.Layouts;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Keys;
using Ak820Driver.Protocol.Macros;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>ak820 macros show</c>: reads the stored macros and the key tables, prints every macro's
/// steps, the keys bound to it and the space used. Read-only queries only.
/// </summary>
internal sealed class MacrosShowCommand(ControlCollectionLocator locator, KeyboardLayout layout)
{
    public async Task<int> ExecuteAsync(ConnectionTarget target, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        if (locator.Find(target)?.ControlCollection is not { } controlCollection)
        {
            output.WriteLine($"No AK820 found on the {target.ToString().ToLowerInvariant()} connection. Run 'ak820 list' to see what is attached.");
            return 1;
        }

        try
        {
            using var transport = HidTransportFactory.Open(controlCollection, new OpcodeSafetyPolicy(OpcodeAllowlists.ReadOnlyQueries), packetLog);
            var queries = new KeyboardQueries(new CommandClient(transport));
            var macros = await new MacroReader(queries).ReadAsync(cancellationToken);
            var keys = KeyAction.ParseTable(await queries.ReadRegionAsync(KeyboardMemoryRegions.KeyMatrix, ResponsePolicy.Default, cancellationToken));
            var fnKeys = KeyAction.ParseTable(await queries.ReadRegionAsync(KeyboardMemoryRegions.FnKeyMatrix, ResponsePolicy.Default, cancellationToken));

            output.WriteLine($"{macros.Count} macro(s), {MacroStorageCodec.BlockBytes(macros)} of {MacroStorageCodec.DefaultBlockSpace} bytes used.");
            foreach (var macro in macros)
            {
                output.WriteLine();
                output.WriteLine($"Macro {macro.Id}: {macro.Actions.Count} step(s), bound to {DescribeBindings(macro.Id, keys, fnKeys)}");
                foreach (var step in macro.Actions)
                {
                    output.WriteLine($"  {(step.IsPress ? "press  " : "release")} {Name(step)}, then wait {step.DelayMilliseconds} ms");
                }
            }

            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }

    private string DescribeBindings(int macroId, KeyAction[] keys, KeyAction[] fnKeys)
    {
        var bindings = Bindings(macroId, keys, string.Empty).Concat(Bindings(macroId, fnKeys, "Fn+")).ToArray();
        return bindings.Length == 0 ? "no key" : string.Join(", ", bindings);
    }

    private IEnumerable<string> Bindings(int macroId, KeyAction[] table, string prefix) =>
        Enumerable.Range(0, KeyAction.SlotCount)
            .Where(slot => table[slot].Page == KeyActionPage.Macro && table[slot].Param1 == macroId)
            .Select(slot => $"{prefix}{layout.Keys.FirstOrDefault(key => key.LedIndex == slot)?.Name ?? $"slot {slot}"} (mode {table[slot].Param2}, count {table[slot].Param3})");

    private string Name(MacroAction step) => step.Kind switch
    {
        MacroActionKind.Keyboard => layout.Keys.FirstOrDefault(key => key.HidUsage == step.Code)?.Name ?? HidUsageNames.Find(step.Code) ?? $"HID 0x{step.Code:X2}",
        MacroActionKind.Mouse => step.Code switch
        {
            1 => "mouse left",
            2 => "mouse right",
            4 => "mouse middle",
            _ => $"mouse buttons 0x{step.Code:X2}",
        },
        _ => $"{step.Kind} 0x{step.Code:X2}",
    };
}
