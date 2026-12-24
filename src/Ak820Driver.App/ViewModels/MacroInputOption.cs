using Ak820Driver.Core.Layouts;
using Ak820Driver.Protocol.Keys;
using Ak820Driver.Protocol.Macros;

namespace Ak820Driver.App.ViewModels;

/// <summary>A key or mouse button a macro step can use.</summary>
public sealed record MacroInputOption(MacroInput Input, string Title)
{
    private static readonly MacroInputOption[] MouseButtons =
    [
        new(new MacroInput(MacroActionKind.Mouse, 1), "Mouse left"),
        new(new MacroInput(MacroActionKind.Mouse, 2), "Mouse right"),
        new(new MacroInput(MacroActionKind.Mouse, 4), "Mouse middle"),
        new(new MacroInput(MacroActionKind.Mouse, 8), "Mouse back"),
        new(new MacroInput(MacroActionKind.Mouse, 16), "Mouse forward"),
    ];

    /// <summary>Mouse buttons first, then the keys of the board, then keys it only has on the Fn layer.</summary>
    public static IReadOnlyList<MacroInputOption> Create(KeyboardLayout layout)
    {
        var boardKeys = layout.Keys.Where(key => key.HidUsage is > 0 and <= byte.MaxValue).Select(key => Key(key.HidUsage, key.Name));
        var otherKeys = Enumerable.Range(1, byte.MaxValue)
            .Where(usage => HidUsageNames.Find(usage) is not null)
            .Select(usage => Key(usage, HidUsageNames.Find(usage)!));
        return [.. MouseButtons, .. boardKeys.Concat(otherKeys).DistinctBy(option => option.Input)];
    }

    /// <summary>The title, so typing in the open picker finds a key.</summary>
    public override string ToString() => Title;

    private static MacroInputOption Key(int usage, string name) => new(new MacroInput(MacroActionKind.Keyboard, (byte)usage), name);
}
