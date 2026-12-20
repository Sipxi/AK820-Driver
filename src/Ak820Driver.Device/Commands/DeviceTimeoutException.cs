namespace Ak820Driver.Device.Commands;

/// <summary>Thrown when the device does not answer a request after all retries.</summary>
public sealed class DeviceTimeoutException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">What timed out.</param>
    public DeviceTimeoutException(string message)
        : base(message)
    {
    }
}
