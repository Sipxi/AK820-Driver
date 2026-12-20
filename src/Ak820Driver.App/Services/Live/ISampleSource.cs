namespace Ak820Driver.App.Services.Live;

/// <summary>Something that can be measured again and again. Used and disposed on one thread.</summary>
public interface ISampleSource<out T> : IDisposable
    where T : class
{
    /// <summary>Takes one measurement, or returns null when there is none right now.</summary>
    T? Read();
}
