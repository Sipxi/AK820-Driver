namespace Ak820Driver.Core.Devices;

/// <summary>Result of classifying one physical device.</summary>
/// <param name="Profile">The detected protocol family.</param>
/// <param name="ControlCollection">The collection commands go to, or <c>null</c> if unknown.</param>
public sealed record ProtocolProfileDetection(ProtocolProfile Profile, HidCollectionInfo? ControlCollection);
