namespace Ak820Driver.Imaging;

/// <summary>How a picture that is not square goes onto the square screen.</summary>
public enum ScreenFit
{
    /// <summary>Fill the screen and cut off what sticks out, keeping the center.</summary>
    Crop,

    /// <summary>Show the whole picture and fill the rest with black.</summary>
    Fit,
}
