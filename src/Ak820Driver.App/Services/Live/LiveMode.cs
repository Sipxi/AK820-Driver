using Ak820Driver.Effects;

namespace Ak820Driver.App.Services.Live;

/// <summary>A live mode as shown in the picker.</summary>
/// <param name="Name">Stable name used in settings.</param>
/// <param name="Title">Name shown in the app.</param>
/// <param name="Description">One line about what it does.</param>
/// <param name="Note">What to know before using it.</param>
/// <param name="FramesPerSecond">Frame rate the mode needs.</param>
/// <param name="Start">Starts whatever the mode watches and returns the effect to draw.</param>
public sealed record LiveMode(string Name, string Title, string Description, string Note, int FramesPerSecond, Func<LiveModeRun> Start);

/// <summary>A started live mode.</summary>
/// <param name="Effect">What to draw.</param>
/// <param name="Source">What feeds the effect, stopped together with the mode; null when nothing does.</param>
public sealed record LiveModeRun(IFrameEffect Effect, IDisposable? Source);
