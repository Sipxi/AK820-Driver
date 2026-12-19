using KeyPulse.Cli.Commands;
using KeyPulse.Device.Discovery;

var enumerator = new HidSharpCollectionEnumerator();
var listCommand = new ListDevicesCommand(enumerator, new HidDeviceFormatter());
var infoCommand = new ShowDeviceInfoCommand(new ControlCollectionLocator(enumerator), new DeviceInfoFormatter());

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

var commandName = args.Length > 0 ? args[0] : string.Empty;
var options = args.Skip(1).ToHashSet(StringComparer.Ordinal);

return commandName switch
{
    "list" when options.IsSubsetOf(["--all"]) =>
        listCommand.Execute(includeAllVendors: options.Contains("--all"), Console.Out),
    "info" when options.IsSubsetOf(["--dongle", "--debug"]) =>
        await infoCommand.ExecuteAsync(
            options.Contains("--dongle") ? ConnectionTarget.Dongle : ConnectionTarget.Wired,
            isDebugLogEnabled: options.Contains("--debug"),
            Console.Out,
            cancellation.Token),
    _ => PrintUsage(Console.Error),
};

static int PrintUsage(TextWriter output)
{
    output.WriteLine("KeyPulse diagnostics CLI");
    output.WriteLine();
    output.WriteLine("Usage:");
    output.WriteLine("  keypulse list [--all]            List devices and HID collections. Sends nothing.");
    output.WriteLine("  keypulse info [--dongle] [--debug]");
    output.WriteLine("                                   Read GET_DEVICE_INFO (cable by default). Read-only.");
    output.WriteLine("                                   --debug writes every packet to %APPDATA%\\KeyPulse\\logs.");
    return 2;
}
