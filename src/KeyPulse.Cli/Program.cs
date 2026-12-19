using KeyPulse.Cli;
using KeyPulse.Cli.Commands;
using KeyPulse.Device.Backup;
using KeyPulse.Device.Discovery;
using KeyPulse.Device.Logging;

var enumerator = new HidSharpCollectionEnumerator();
var locator = new ControlCollectionLocator(enumerator);
var listCommand = new ListDevicesCommand(enumerator, new HidDeviceFormatter());
var infoCommand = new ShowDeviceInfoCommand(locator, new DeviceInfoFormatter());
var backupCommand = new BackupCommand(locator, new BackupStore(AppDataPaths.BackupDirectory));

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

var commandName = args.Length > 0 ? args[0] : string.Empty;
var options = args.Skip(1).ToHashSet(StringComparer.Ordinal);
var target = options.Contains("--dongle") ? ConnectionTarget.Dongle : ConnectionTarget.Wired;
string[] deviceOptions = ["--dongle", "--debug"];

return commandName switch
{
    "list" when options.IsSubsetOf(["--all"]) =>
        listCommand.Execute(includeAllVendors: options.Contains("--all"), Console.Out),
    "info" when options.IsSubsetOf(deviceOptions) =>
        await infoCommand.ExecuteAsync(target, CreatePacketLog(options, Console.Out), Console.Out, cancellation.Token),
    "backup" when options.IsSubsetOf(deviceOptions) =>
        await backupCommand.ExecuteAsync(target, CreatePacketLog(options, Console.Out), Console.Out, cancellation.Token),
    _ => PrintUsage(Console.Error),
};

static IPacketLog CreatePacketLog(IReadOnlySet<string> options, TextWriter output)
{
    if (!options.Contains("--debug"))
    {
        return NullPacketLog.Instance;
    }

    var packetLog = new RotatingFilePacketLog(AppDataPaths.PacketLogFile);
    output.WriteLine($"Packet log: {packetLog.LogFilePath}");
    return packetLog;
}

static int PrintUsage(TextWriter output)
{
    output.WriteLine("KeyPulse diagnostics CLI");
    output.WriteLine();
    output.WriteLine("Usage:");
    output.WriteLine("  keypulse list [--all]                List devices and HID collections. Sends nothing.");
    output.WriteLine("  keypulse info [--dongle] [--debug]   Read device info. Read-only.");
    output.WriteLine("  keypulse backup [--dongle] [--debug] Save all stored settings to %APPDATA%\\KeyPulse\\backups. Read-only.");
    output.WriteLine();
    output.WriteLine("  --dongle  use the 2.4 GHz dongle instead of the USB cable");
    output.WriteLine("  --debug   log every packet to %APPDATA%\\KeyPulse\\logs\\packets.log");
    return 2;
}
