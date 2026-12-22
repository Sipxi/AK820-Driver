using Ak820Driver.Device.Discovery;

namespace Ak820Driver.Device.Streaming;

/// <summary>
/// Which connection to use when several are attached: the cable first, because a plugged-in keyboard
/// switches to it and the dongle goes quiet; the dongle otherwise. Enumerates only.
/// </summary>
public sealed class ConnectionChoice(ControlCollectionLocator locator)
{
    /// <summary>The attached connections, best first.</summary>
    /// <returns>Cable and dongle, those that are attached.</returns>
    public IReadOnlyList<ConnectionTarget> AttachedInOrder()
    {
        var attached = new List<ConnectionTarget>(2);
        if (locator.Find(ConnectionTarget.Wired) is not null)
        {
            attached.Add(ConnectionTarget.Wired);
        }

        if (locator.Find(ConnectionTarget.Dongle) is not null)
        {
            attached.Add(ConnectionTarget.Dongle);
        }

        return attached;
    }

    /// <summary>Whether an open connection should stay: it is still attached and nothing better is.</summary>
    /// <param name="current">The open connection.</param>
    /// <returns>False when it vanished or the cable was plugged in while on the dongle.</returns>
    public bool ShouldKeep(ConnectionTarget current)
    {
        var attached = AttachedInOrder();
        return attached.Count > 0 && attached[0] == current;
    }
}
