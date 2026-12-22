using Ak820Driver.Core.Layouts;
using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Protocol.Keys;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>ak820 keys set --key NAME --to NAME</c>: makes one key send what another key of the layout
/// sends, or with <c>--to default</c> clears its slot. Backs up first, changes only that slot, writes the whole table and verifies it. Fn layer untouched.
/// </summary>
internal sealed class KeysSetCommand(ControlCollectionLocator locator, BackupStore store, KeyboardLayout layout)
{
    /// <summary>The target name that clears the slot (page 0): the firmware decides what the key does.</summary>
    private const string DefaultName = "default";

    public Task<int> ExecuteAsync(string keyName, string targetName, ConnectionTarget target, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        var isDefault = string.Equals(targetName, DefaultName, StringComparison.OrdinalIgnoreCase);
        var targetKey = Find(targetName);
        if (Find(keyName) is not { } key || (!isDefault && targetKey is null))
        {
            output.WriteLine($"Unknown key '{(Find(keyName) is null ? keyName : targetName)}'. Use the names 'ak820 keys show' prints, e.g. Caps or Esc, or 'default'.");
            return Task.FromResult(2);
        }

        var action = isDefault ? default : KeyAction.Keyboard(targetKey!.HidUsage);
        return KeyTableSession.RunAsync(locator, store, target, KeyLayer.Normal, current =>
        {
            var before = KeyAction.ParseTable(current)[key.LedIndex];
            output.WriteLine($"Slot {key.LedIndex} ({key.Name}): {Describe(before)} -> {Describe(action)}");
            return KeyAction.WithSlot(current, key.LedIndex, action);
        }, packetLog, output, cancellationToken);
    }

    private LayoutKey? Find(string name) =>
        layout.Keys.FirstOrDefault(key => string.Equals(key.Name, name, StringComparison.OrdinalIgnoreCase));

    private string Describe(KeyAction action) =>
        KeyActionNames.Describe(action, usage => layout.Keys.FirstOrDefault(key => key.HidUsage == usage)?.Name ?? HidUsageNames.Find(usage));
}
