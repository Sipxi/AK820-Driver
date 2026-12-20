using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Cli.Commands;

/// <summary>One-line, human-readable description of an LED effect.</summary>
internal static class LedEffectFormatter
{
    public static string Format(LedEffect effect) =>
        $"mode 0x{effect.Mode:X2}, color {effect.Red:X2}{effect.Green:X2}{effect.Blue:X2}, " +
        $"secondary {effect.SecondaryRed:X2}{effect.SecondaryGreen:X2}{effect.SecondaryBlue:X2}, color mode {effect.ColorMode}, " +
        $"brightness {effect.Brightness}, speed {effect.Speed}, direction {effect.Direction}, type {effect.EffectModeType}";
}
