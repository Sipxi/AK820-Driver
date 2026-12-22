namespace Ak820Driver.Imaging;

/// <summary>The file is not a picture that can be read, or it is too big.</summary>
public sealed class UnsupportedImageException : Exception
{
    /// <summary>Creates the exception.</summary>
    public UnsupportedImageException()
    {
    }

    /// <summary>Creates the exception with a message for the user.</summary>
    /// <param name="message">What went wrong.</param>
    public UnsupportedImageException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with a message and its cause.</summary>
    /// <param name="message">What went wrong.</param>
    /// <param name="innerException">The cause.</param>
    public UnsupportedImageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
