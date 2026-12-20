using KeyPulse.Cli;
using KeyPulse.Cli.Commands;
using KeyPulse.Core.Audio;
using KeyPulse.Core.Layouts;
using KeyPulse.Core.Lighting;
using KeyPulse.Device.Backup;
using KeyPulse.Device.Discovery;
using KeyPulse.Device.Logging;
using KeyPulse.Effects;
using KeyPulse.Effects.Music;

var enumerator = new HidSharpCollectionEnumerator();
var locator = new ControlCollectionLocator(enumerator);
var backupStore = new BackupStore(AppDataPaths.BackupDirectory);
var listCommand = new ListDevicesCommand(enumerator, new HidDeviceFormatter());
var infoCommand = new ShowDeviceInfoCommand(locator, new DeviceInfoFormatter());
var backupCommand = new BackupCommand(locator, backupStore);
var applyEffectCommand = new ApplyLedEffectCommand(locator, backupStore);
var testFrameCommand = new SendTestFrameCommand(locator);
var chaseCommand = new LedChaseCommand(locator);
var sweepCommand = new SweepCommand(locator);
IFrameEffect[] musicEffects = [new SpectrumColumnsEffect(), new BassPulseEffect(), new BeatRippleEffect(), new CenterVuEffect(), new SparkleEffect()];

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

var arguments = CommandLineArguments.Parse(args);
if (arguments is null)
{
    return PrintUsage(Console.Error);
}

var target = arguments.Flags.Contains("--dongle") ? ConnectionTarget.Dongle : ConnectionTarget.Wired;
const int MaxHoldSeconds = 10;
const int DefaultChaseStepMilliseconds = 300;
const int DefaultSweepFramesPerSecond = 30;
const int MaxSweepFramesPerSecond = 60;
const int DefaultSweepSeconds = 5;
const int DefaultMusicFramesPerSecond = 30;
const int MaxMusicSeconds = 3600;
string[] deviceOptions = ["--dongle", "--debug"];
string[] effectSetOptions = ["--dongle", "--debug", "--color", "--brightness", "--speed"];

return arguments switch
{
    { CommandName: "list", Positionals: [] } when arguments.UsesOnly("--all") =>
        listCommand.Execute(includeAllVendors: arguments.Flags.Contains("--all"), Console.Out),
    { CommandName: "info", Positionals: [] } when arguments.UsesOnly(deviceOptions) =>
        await infoCommand.ExecuteAsync(target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "backup", Positionals: [] } when arguments.UsesOnly(deviceOptions) =>
        await backupCommand.ExecuteAsync(target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "effect", Positionals: ["restore", var backupPath] } when arguments.UsesOnly(deviceOptions) =>
        await RestoreEffectAsync(backupPath),
    { CommandName: "effect", Positionals: ["set"] } when arguments.UsesOnly(effectSetOptions) =>
        await SetEffectAsync(),
    { CommandName: "frame", Positionals: [] } when arguments.UsesOnly("--color", "--no-wait", "--hold", "--dongle", "--debug") =>
        await SendTestFrameAsync(),
    { CommandName: "chase", Positionals: [] } when arguments.UsesOnly("--step-ms", "--keys", "--dongle", "--debug") =>
        await ChaseAsync(),
    { CommandName: "sweep", Positionals: [] } when arguments.UsesOnly("--fps", "--seconds", "--dongle", "--debug") =>
        await SweepAsync(),
    { CommandName: "music", Positionals: [] } when arguments.UsesOnly("--effect", "--fps", "--seconds", "--sensitivity", "--brightness", "--dongle", "--debug") =>
        await MusicAsync(),
    { CommandName: "typing-demo", Positionals: [] } when arguments.UsesOnly("--color", "--fps", "--dongle", "--debug") =>
        await TypingDemoAsync(),
    _ => PrintUsage(Console.Error),
};

async Task<int> TypingDemoAsync()
{
    var color = new RgbColor(0xFF, 0x4D, 0x00);
    if (arguments.Values.TryGetValue("--color", out var colorText) && !RgbColor.TryParseHex(colorText, out color))
    {
        Console.Out.WriteLine("--color expects RRGGBB.");
        return 2;
    }

    if (!TryReadNumber("--fps", 1, MaxSweepFramesPerSecond, 60, out var framesPerSecond))
    {
        return 2;
    }

    return await new TypingDemoCommand(locator).ExecuteAsync(
        KnownLayouts.Ak820ProAnsi, color, framesPerSecond, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token);
}

async Task<int> MusicAsync()
{
    if (!OperatingSystem.IsWindows())
    {
        Console.Out.WriteLine("Audio capture needs Windows.");
        return 2;
    }

    if (!arguments.Flags.Contains("--dongle"))
    {
        Console.Out.WriteLine("Only the 2.4G stream is implemented: pass --dongle.");
        return 2;
    }

    var effectName = arguments.Values.GetValueOrDefault("--effect", musicEffects[0].Name);
    var effect = musicEffects.FirstOrDefault(candidate => candidate.Name == effectName);
    if (effect is null)
    {
        Console.Out.WriteLine($"Unknown effect '{effectName}'. Available: {string.Join(", ", musicEffects.Select(candidate => candidate.Name))}.");
        return 2;
    }

    if (!TryReadNumber("--fps", 1, MaxSweepFramesPerSecond, DefaultMusicFramesPerSecond, out var framesPerSecond)
        || !TryReadNumber("--seconds", 1, MaxMusicSeconds, 0, out var seconds)
        || !TryReadNumber("--brightness", 1, 100, 100, out var brightnessPercent))
    {
        return 2;
    }

    var sensitivity = AnalyzerTuning.Default.Sensitivity;
    if (arguments.Values.TryGetValue("--sensitivity", out var sensitivityText)
        && (!double.TryParse(sensitivityText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out sensitivity)
            || sensitivity is < AnalyzerTuning.MinimumSensitivity or > AnalyzerTuning.MaximumSensitivity))
    {
        Console.Out.WriteLine($"--sensitivity expects {AnalyzerTuning.MinimumSensitivity}-{AnalyzerTuning.MaximumSensitivity}, got '{sensitivityText}'.");
        return 2;
    }

    var layout = KnownLayouts.Ak820ProAnsi;
    var options = new MusicOptions(
        framesPerSecond,
        AnalyzerTuning.Default with { Sensitivity = sensitivity },
        brightnessPercent / 100.0,
        seconds > 0 ? TimeSpan.FromSeconds(seconds) : null);
    return await new MusicCommand(locator).ExecuteAsync(
        layout, effect, options, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token);
}

async Task<int> SweepAsync()
{
    if (!arguments.Flags.Contains("--dongle"))
    {
        Console.Out.WriteLine("Only the 2.4G stream is implemented: pass --dongle.");
        return 2;
    }

    if (!TryReadNumber("--fps", 1, MaxSweepFramesPerSecond, DefaultSweepFramesPerSecond, out var framesPerSecond)
        || !TryReadNumber("--seconds", 1, MaxHoldSeconds, DefaultSweepSeconds, out var seconds))
    {
        return 2;
    }

    var layout = KnownLayouts.Ak820ProAnsi;
    return await sweepCommand.ExecuteAsync(
        layout, framesPerSecond, TimeSpan.FromSeconds(seconds), CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token);
}

bool TryReadNumber(string option, int minimum, int maximum, int defaultValue, out int value)
{
    value = defaultValue;
    if (!arguments.Values.TryGetValue(option, out var text))
    {
        return true;
    }

    if (int.TryParse(text, out value) && value >= minimum && value <= maximum)
    {
        return true;
    }

    Console.Out.WriteLine($"{option} expects {minimum}-{maximum}, got '{text}'.");
    return false;
}

async Task<int> ChaseAsync()
{
    if (!arguments.Flags.Contains("--dongle"))
    {
        Console.Out.WriteLine("Only the 2.4G stream is implemented: pass --dongle.");
        return 2;
    }

    var stepMilliseconds = DefaultChaseStepMilliseconds;
    if (arguments.Values.TryGetValue("--step-ms", out var stepText)
        && (!int.TryParse(stepText, out stepMilliseconds) || stepMilliseconds is < 50 or > 5000))
    {
        Console.Out.WriteLine($"--step-ms expects 50-5000, got '{stepText}'.");
        return 2;
    }

    var layout = KnownLayouts.Ak820ProAnsi;
    IReadOnlyList<int> positions = Enumerable.Range(0, layout.Keys.Count).ToArray();
    if (arguments.Values.TryGetValue("--keys", out var keyNames))
    {
        var requested = keyNames.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var unknown = requested.Where(name => layout.IndexOf(name) < 0).ToArray();
        if (unknown.Length > 0)
        {
            Console.Out.WriteLine($"Unknown key(s): {string.Join(", ", unknown)}. Names are listed in layouts/ak820pro-ansi.json.");
            return 2;
        }

        positions = requested.Select(layout.IndexOf).ToArray();
    }

    return await chaseCommand.ExecuteAsync(
        layout, positions, TimeSpan.FromMilliseconds(stepMilliseconds), CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token);
}

async Task<int> SendTestFrameAsync()
{
    if (!arguments.Flags.Contains("--dongle"))
    {
        Console.Out.WriteLine("Only the 2.4G stream is implemented: pass --dongle.");
        return 2;
    }

    if (!arguments.Values.TryGetValue("--color", out var colorText) || !RgbColor.TryParseHex(colorText, out var color))
    {
        Console.Out.WriteLine("--color RRGGBB is required.");
        return 2;
    }

    var hold = TimeSpan.Zero;
    if (arguments.Values.TryGetValue("--hold", out var holdText))
    {
        if (!int.TryParse(holdText, out var holdSeconds) || holdSeconds is < 1 or > MaxHoldSeconds)
        {
            Console.Out.WriteLine($"--hold expects 1-{MaxHoldSeconds} seconds, got '{holdText}'.");
            return 2;
        }

        hold = TimeSpan.FromSeconds(holdSeconds);
    }

    return await testFrameCommand.ExecuteAsync(color, waitForEachChunk: !arguments.Flags.Contains("--no-wait"), hold, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token);
}

async Task<int> RestoreEffectAsync(string backupPath)
{
    if (!LedEffectBackupLoader.TryLoad(backupPath, Console.Out, out var savedEffect))
    {
        return 1;
    }

    return await applyEffectCommand.ExecuteAsync(
        _ => savedEffect, target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token);
}

async Task<int> SetEffectAsync()
{
    if (!LedEffectChange.TryParse(arguments.Values, Console.Out, out var change))
    {
        return 2;
    }

    if (change.IsEmpty)
    {
        Console.Out.WriteLine("Nothing to change: pass --color, --brightness or --speed.");
        return 2;
    }

    return await applyEffectCommand.ExecuteAsync(
        change.ApplyTo, target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token);
}

static IPacketLog CreatePacketLog(CommandLineArguments arguments, TextWriter output)
{
    if (!arguments.Flags.Contains("--debug"))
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
    output.WriteLine("  keypulse effect set [--color RRGGBB] [--brightness 1-6] [--speed 1-6] [--dongle] [--debug]");
    output.WriteLine("                                       Back up, then change the LED effect and verify it.");
    output.WriteLine("  keypulse effect restore <backup.json> [--dongle] [--debug]");
    output.WriteLine("                                       Back up, then write the LED effect from a backup and verify it.");
    output.WriteLine("  keypulse frame --color RRGGBB --dongle [--no-wait] [--debug]");
    output.WriteLine("                                       Send one live frame, all keys one color. Writes no settings.");
    output.WriteLine("                                       --no-wait sends all chunks first, then lists the answers.");
    output.WriteLine("  keypulse frame --color RRGGBB --dongle --hold SECONDS [--debug]");
    output.WriteLine("                                       Repeat the frame every 50 ms for 1-10 seconds.");
    output.WriteLine("  keypulse chase --dongle [--keys Esc,F1,...] [--step-ms 300] [--debug]");
    output.WriteLine("                                       Light one key at a time, in layout order or the given order.");
    output.WriteLine("  keypulse sweep --dongle [--fps 30] [--seconds 5] [--debug]");
    output.WriteLine("                                       Slide a bar across the board and report the achieved FPS.");
    output.WriteLine("  keypulse music --dongle [--effect spectrum|bass|ripple|vu|sparkle] [--sensitivity 0.25-4] [--brightness 1-100]");
    output.WriteLine("                 [--fps 30] [--seconds N] [--debug]");
    output.WriteLine("                                       Light the keyboard to what the PC plays. Ctrl+C stops.");
    output.WriteLine("  keypulse typing-demo --dongle [--color RRGGBB] [--fps 60] [--debug]");
    output.WriteLine("                                       Dark on press with simulated presses on A..L.");
    output.WriteLine();
    output.WriteLine("  --dongle  use the 2.4 GHz dongle instead of the USB cable");
    output.WriteLine("  --debug   log every packet to %APPDATA%\\KeyPulse\\logs\\packets.log");
    return 2;
}
