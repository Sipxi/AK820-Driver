namespace Ak820Driver.Core.Profiles;

/// <summary>What the app is set to show, including the choices of the sources that are off.</summary>
/// <param name="Source">What lights the keys.</param>
/// <param name="MusicEffect">Name of the music effect.</param>
/// <param name="MusicPalette">Name of the music palette.</param>
/// <param name="LiveMode">Name of the live mode.</param>
/// <param name="LivePalette">Name of the live palette.</param>
public sealed record LightingSelection(LightingSource Source, string MusicEffect, string MusicPalette, string LiveMode, string LivePalette);
