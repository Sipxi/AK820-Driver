using Ak820Driver.Device.Transport;

namespace Ak820Driver.Device.Tests.Fakes;

/// <summary>Records writes and answers reads from a script; an empty script means "timeout".</summary>
internal sealed class ScriptedTransport : IHidTransport
{
    private readonly Queue<byte[]?> scriptedReads = new();

    public List<byte[]> WrittenReports { get; } = [];

    public int OutputReportLength => 64;

    public bool IsDisposed { get; private set; }

    public ScriptedTransport ThenRead(params byte[] report)
    {
        scriptedReads.Enqueue(report);
        return this;
    }

    public ScriptedTransport ThenTimeOut()
    {
        scriptedReads.Enqueue(null);
        return this;
    }

    public Task WriteAsync(ReadOnlyMemory<byte> reportPayload, CancellationToken cancellationToken)
    {
        WrittenReports.Add(reportPayload.ToArray());
        return Task.CompletedTask;
    }

    public Task<byte[]?> ReadAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        Task.FromResult(scriptedReads.Count > 0 ? scriptedReads.Dequeue() : null);

    public void Dispose() => IsDisposed = true;
}
