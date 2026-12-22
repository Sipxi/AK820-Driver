using Ak820Driver.Protocol.Screen;

namespace Ak820Driver.Imaging;

/// <summary>A picture or animation ready for the keyboard screen.</summary>
/// <param name="Frames">The frames to send, already 128 × 128.</param>
/// <param name="SourceFrameCount">How many frames the file had.</param>
/// <param name="SourceWidth">Width of the file's picture, after turning it upright.</param>
/// <param name="SourceHeight">Height of the file's picture, after turning it upright.</param>
public sealed record PreparedScreenImage(IReadOnlyList<ScreenFrame> Frames, int SourceFrameCount, int SourceWidth, int SourceHeight)
{
    /// <summary>True when the file is an animation.</summary>
    public bool IsAnimated => SourceFrameCount > 1;

    /// <summary>Length of one loop of the animation; zero for a still picture.</summary>
    public TimeSpan LoopDuration => IsAnimated ? Frames.Aggregate(TimeSpan.Zero, (sum, frame) => sum + frame.Delay) : TimeSpan.Zero;
}
