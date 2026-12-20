using Ak820Driver.Core.Hotkeys;

namespace Ak820Driver.App.Services.Hotkeys;

/// <summary>One combination to register.</summary>
/// <param name="Id">Identifies the hotkey when it is pressed.</param>
/// <param name="Gesture">The key combination.</param>
/// <param name="RepeatsWhileHeld">Whether holding the keys down keeps firing.</param>
public sealed record HotkeyRegistration(int Id, HotkeyGesture Gesture, bool RepeatsWhileHeld);
