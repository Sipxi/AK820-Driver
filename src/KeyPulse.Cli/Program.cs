using KeyPulse.Cli.Commands;
using KeyPulse.Device.Discovery;

var listCommand = new ListDevicesCommand(new HidSharpCollectionEnumerator(), new HidDeviceFormatter());

return args switch
{
    ["list"] => listCommand.Execute(includeAllVendors: false, Console.Out),
    ["list", "--all"] => listCommand.Execute(includeAllVendors: true, Console.Out),
    _ => PrintUsage(Console.Error),
};

static int PrintUsage(TextWriter output)
{
    output.WriteLine("KeyPulse diagnostics CLI");
    output.WriteLine();
    output.WriteLine("Usage:");
    output.WriteLine("  keypulse list          List vendor 0x0C45 (Sonix) devices and their HID collections. Read-only.");
    output.WriteLine("  keypulse list --all    List HID devices of every vendor. Read-only.");
    return 2;
}
