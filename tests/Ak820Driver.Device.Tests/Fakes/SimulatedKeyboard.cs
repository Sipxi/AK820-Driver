using Ak820Driver.Device.Transport;

namespace Ak820Driver.Device.Tests.Fakes;

/// <summary>
/// Answers every request frame like the keyboard would, serving bytes from per-opcode memory.
/// Opcodes listed in <see cref="SilentOpcodes"/> never answer. A write opcode mapped with
/// <see cref="StoresWritesFor"/> copies its payload into the memory of the matching read opcode.
/// </summary>
internal sealed class SimulatedKeyboard : IHidTransport
{
    private const int ChunkCapacity = 56;
    private readonly Dictionary<byte, byte[]> memoryByOpcode = [];
    private readonly Dictionary<byte, byte> readOpcodeByWriteOpcode = [];
    private byte[]? pendingResponse;

    public List<byte[]> WrittenReports { get; } = [];

    public HashSet<byte> SilentOpcodes { get; } = [];

    public int OutputReportLength => 64;

    public SimulatedKeyboard WithMemory(byte opcode, byte[] memory)
    {
        memoryByOpcode[opcode] = memory;
        return this;
    }

    public SimulatedKeyboard StoresWritesFor(byte writeOpcode, byte readOpcode, byte[] initialMemory)
    {
        readOpcodeByWriteOpcode[writeOpcode] = readOpcode;
        return WithMemory(readOpcode, initialMemory);
    }

    public Task WriteAsync(ReadOnlyMemory<byte> reportPayload, CancellationToken cancellationToken)
    {
        var request = reportPayload.ToArray();
        WrittenReports.Add(request);
        pendingResponse = SilentOpcodes.Contains(request[1]) ? null : BuildResponse(request);
        return Task.CompletedTask;
    }

    public Task<byte[]?> ReadAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        var response = pendingResponse;
        pendingResponse = null;
        return Task.FromResult(response);
    }

    public void Dispose()
    {
    }

    private byte[] BuildResponse(byte[] request)
    {
        var opcode = request[1];
        var address = request[3] | request[4] << 8;
        if (readOpcodeByWriteOpcode.TryGetValue(opcode, out var readOpcode))
        {
            StoreWrite(memoryByOpcode[readOpcode], address, request);
            return Reports.Response(opcode, []);
        }

        var memory = memoryByOpcode.GetValueOrDefault(opcode, []);
        var chunk = memory.Skip(address).Take(ChunkCapacity).ToArray();
        return Reports.Response(opcode, chunk);
    }

    private static void StoreWrite(byte[] memory, int address, byte[] request)
    {
        var length = request[2];
        request.AsSpan(8, length).CopyTo(memory.AsSpan(address));
    }
}
