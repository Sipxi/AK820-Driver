namespace Ak820Driver.Device.Screen;

/// <summary>The keyboard is not plugged in by cable, or was unplugged.</summary>
public sealed class CableNotConnectedException : IOException
{
    /// <summary>Creates the exception with the default message.</summary>
    public CableNotConnectedException()
        : base("Plug the keyboard in by cable: the screen takes pictures only over USB.")
    {
    }

    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">What went wrong.</param>
    public CableNotConnectedException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with a message and its cause.</summary>
    /// <param name="message">What went wrong.</param>
    /// <param name="innerException">The cause.</param>
    public CableNotConnectedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
