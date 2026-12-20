namespace Ak820Driver.App.Services.Live;

/// <summary>Reads a source at a fixed interval on its own thread and keeps the newest value.</summary>
public sealed class LatestValueSampler<T> : IDisposable
    where T : class
{
    private readonly ManualResetEventSlim stop = new();
    private readonly Thread thread;
    private T? latest;

    /// <param name="name">Thread name for debugging.</param>
    /// <param name="interval">Time between readings.</param>
    /// <param name="openSource">Opens the source on the sampling thread.</param>
    public LatestValueSampler(string name, TimeSpan interval, Func<ISampleSource<T>> openSource)
    {
        thread = new Thread(() => Run(interval, openSource)) { IsBackground = true, Name = name };
        thread.Start();
    }

    /// <summary>The newest value, or null before the first one.</summary>
    public T? Latest => Volatile.Read(ref latest);

    public void Dispose()
    {
        stop.Set();
        if (thread.Join(TimeSpan.FromSeconds(2)))
        {
            stop.Dispose();
        }
    }

    private void Run(TimeSpan interval, Func<ISampleSource<T>> openSource)
    {
        using var source = openSource();
        do
        {
            if (source.Read() is { } value)
            {
                Volatile.Write(ref latest, value);
            }
        }
        while (!stop.Wait(interval));
    }
}
