using Ak820Driver.Core.Layouts;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Keys;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>ak820 keys show</c>: reads the key table, the Fn layer and the default Fn layer and prints
/// what every key does. Read-only queries only.
/// </summary>
internal sealed class KeysShowCommand(ControlCollectionLocator locator, KeyboardLayout layout)
{
    private const string SameAsDefault = "=";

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
            var keys = KeyAction.ParseTable(await queries.ReadRegionAsync(KeyboardMemoryRegions.KeyMatrix, ResponsePolicy.Default, cancellationToken));
            var fnKeys = KeyAction.ParseTable(await queries.ReadRegionAsync(KeyboardMemoryRegions.FnKeyMatrix, ResponsePolicy.Default, cancellationToken));
            var defaultFnKeys = KeyAction.ParseTable(await queries.ReadRegionAsync(KeyboardMemoryRegions.DefaultFnKeyMatrix, ResponsePolicy.Default, cancellationToken));
            PrintKeys(keys, fnKeys, defaultFnKeys, output);
            PrintOtherSlots(keys, fnKeys, output);
            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }

    private void PrintKeys(KeyAction[] keys, KeyAction[] fnKeys, KeyAction[] defaultFnKeys, TextWriter output)
    {
        output.WriteLine($"{"Key",-10} {"Slot",4}  {"Pressed",-28} {"With Fn",-34} Fn default");
        foreach (var key in layout.Keys)
        {
            var slot = key.LedIndex;
            var defaultFn = fnKeys[slot] == defaultFnKeys[slot] ? SameAsDefault : Describe(defaultFnKeys[slot]);
            output.WriteLine($"{Title(key),-10} {slot,4}  {Describe(keys[slot]),-28} {Describe(fnKeys[slot]),-34} {defaultFn}");
        }
    }

    private void PrintOtherSlots(KeyAction[] keys, KeyAction[] fnKeys, TextWriter output)
    {
        var layoutSlots = layout.Keys.Select(key => key.LedIndex).ToHashSet();
        var otherSlots = Enumerable.Range(0, KeyAction.SlotCount)
            .Where(slot => !layoutSlots.Contains(slot) && (keys[slot] != default || fnKeys[slot] != default))
            .ToArray();
        output.WriteLine();
        output.WriteLine(otherSlots.Length == 0
            ? "No other slot is in use."
            : "Slots without a key in the layout (the knob, perhaps):");
        foreach (var slot in otherSlots)
        {
            output.WriteLine($"{"?",-10} {slot,4}  {Describe(keys[slot]),-28} {Describe(fnKeys[slot])}");
        }
    }

    private string Describe(KeyAction action) => KeyActionNames.Describe(action, UsageName);

    private string? UsageName(int usage) =>
        layout.Keys.FirstOrDefault(key => key.HidUsage == usage) is { } key ? Title(key) : HidUsageNames.Find(usage);

    private static string Title(LayoutKey key) => string.IsNullOrWhiteSpace(key.Label) ? key.Name : key.Label;
}
