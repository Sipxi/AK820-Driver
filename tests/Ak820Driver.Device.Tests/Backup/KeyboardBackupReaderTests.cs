using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Tests.Fakes;
using Ak820Driver.Protocol;

namespace Ak820Driver.Device.Tests.Backup;

public sealed class KeyboardBackupReaderTests
{
    private static readonly BackupSource Source = new("Wired", 0x0C45, 0x880D);
    private static readonly ResponsePolicy FastPolicy = new(TimeSpan.FromMilliseconds(20), MaxRetries: 1);

    [Fact]
    public async Task Reads_every_region_and_decodes_the_led_effect()
    {
        var keyboard = KeyboardWithDeviceInfo()
            .WithMemory((byte)Opcode.GetLedEffect, [0x0B, 0xFF, 0, 0, 0xFF, 0, 0, 0, 0, 5, 3, 0, 0, 0, 0xAA, 0x55])
            .WithMemory((byte)Opcode.GetKey, Enumerable.Range(0, 512).Select(value => (byte)value).ToArray());

        var backup = await ReaderFor(keyboard).ReadAsync(Source, CancellationToken.None);

        Assert.Equal(
            ["game-mode", "led-effect", "custom-led-data", "key-matrix", "fn-key-matrix", "default-fn-key-matrix", "macro-index"],
            backup.Regions.Select(region => region.Name));
        Assert.Equal(0x0B, backup.LedEffect.Mode);
        Assert.Equal("1.20", backup.FirmwareVersion);
        Assert.Equal(1024, backup.Regions.Single(region => region.Name == "key-matrix").DataHex.Length);
        Assert.StartsWith("000102", backup.Regions.Single(region => region.Name == "key-matrix").DataHex, StringComparison.Ordinal);
        Assert.Empty(backup.Warnings);
    }

    [Fact]
    public async Task Reads_macro_blocks_at_the_offsets_from_the_index()
    {
        var macroMemory = new byte[460];
        macroMemory[2 * 4] = 0x90;
        macroMemory[2 * 4 + 1] = 0x01;
        macroMemory[400] = 4;
        macroMemory[404] = 0x11;
        var keyboard = KeyboardWithDeviceInfo().WithMemory((byte)Opcode.GetMacro, macroMemory);

        var backup = await ReaderFor(keyboard).ReadAsync(Source, CancellationToken.None);

        var header = backup.Regions.Single(region => region.Name == "macro-2-header");
        var actions = backup.Regions.Single(region => region.Name == "macro-2-actions");
        Assert.Equal(400, header.Address);
        Assert.Equal(404, actions.Address);
        Assert.Equal(16, actions.DataHex.Length);
        Assert.StartsWith("11", actions.DataHex, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Missing_default_fn_matrix_becomes_a_warning()
    {
        var keyboard = KeyboardWithDeviceInfo();
        keyboard.SilentOpcodes.Add((byte)Opcode.GetDefaultFnKeyMatrix);

        var backup = await ReaderFor(keyboard).ReadAsync(Source, CancellationToken.None);

        Assert.DoesNotContain(backup.Regions, region => region.Name == "default-fn-key-matrix");
        Assert.Contains(backup.Warnings, warning => warning.StartsWith("default-fn-key-matrix", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Only_get_opcodes_are_sent()
    {
        var keyboard = KeyboardWithDeviceInfo();

        await ReaderFor(keyboard).ReadAsync(Source, CancellationToken.None);

        Assert.All(keyboard.WrittenReports, report => Assert.Contains(
            (Opcode)report[1],
            new[] { Opcode.GetDeviceInfo, Opcode.GetGameMode, Opcode.GetLedEffect, Opcode.GetCustomLedData, Opcode.GetKey, Opcode.GetFnKey, Opcode.GetDefaultFnKeyMatrix, Opcode.GetMacro }));
    }

    private static SimulatedKeyboard KeyboardWithDeviceInfo()
    {
        var deviceInfo = new byte[48];
        deviceInfo[8] = 0x20;
        deviceInfo[9] = 0x01;
        return new SimulatedKeyboard().WithMemory((byte)Opcode.GetDeviceInfo, deviceInfo);
    }

    private static KeyboardBackupReader ReaderFor(SimulatedKeyboard keyboard) =>
        new(new KeyboardQueries(new CommandClient(keyboard)), FastPolicy);
}
