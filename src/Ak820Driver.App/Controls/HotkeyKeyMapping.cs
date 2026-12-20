using Ak820Driver.Core.Hotkeys;
using Avalonia.Input;

namespace Ak820Driver.App.Controls;

/// <summary>Translates Avalonia key events to the codes hotkeys are registered with.</summary>
public static class HotkeyKeyMapping
{
    public static HotkeyModifiers ToModifiers(KeyModifiers modifiers) =>
        (modifiers.HasFlag(KeyModifiers.Control) ? HotkeyModifiers.Control : HotkeyModifiers.None)
        | (modifiers.HasFlag(KeyModifiers.Alt) ? HotkeyModifiers.Alt : HotkeyModifiers.None)
        | (modifiers.HasFlag(KeyModifiers.Shift) ? HotkeyModifiers.Shift : HotkeyModifiers.None)
        | (modifiers.HasFlag(KeyModifiers.Meta) ? HotkeyModifiers.Windows : HotkeyModifiers.None);

    /// <summary>The Windows virtual key code, or 0 for a key hotkeys cannot use.</summary>
    public static int ToVirtualKey(Key key) => key switch
    {
        >= Key.A and <= Key.Z => 'A' + (key - Key.A),
        >= Key.D0 and <= Key.D9 => '0' + (key - Key.D0),
        >= Key.F1 and <= Key.F24 => NamedKey("F1") + (key - Key.F1),
        Key.Space => NamedKey("Space"),
        Key.PageUp => NamedKey("PageUp"),
        Key.PageDown => NamedKey("PageDown"),
        Key.End => NamedKey("End"),
        Key.Home => NamedKey("Home"),
        Key.Left => NamedKey("Left"),
        Key.Up => NamedKey("Up"),
        Key.Right => NamedKey("Right"),
        Key.Down => NamedKey("Down"),
        Key.Insert => NamedKey("Insert"),
        Key.Delete => NamedKey("Delete"),
        _ => 0,
    };

    public static bool IsModifier(Key key) => key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
        or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.System;

    private static int NamedKey(string name) => HotkeyKeys.VirtualKeyOf(name) ?? 0;
}
