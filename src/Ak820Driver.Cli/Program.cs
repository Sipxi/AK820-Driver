using Ak820Driver.Cli;
using Ak820Driver.Cli.Commands;
using Ak820Driver.Core.Audio;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Core.Settings;
using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Effects;
using Ak820Driver.Effects.Music;
using Ak820Driver.Protocol.Screen;

var enumerator = new HidSharpCollectionEnumerator();
var locator = new ControlCollectionLocator(enumerator);
var backupStore = new BackupStore(AppDataPaths.BackupDirectory);
var listCommand = new ListDevicesCommand(enumerator, new HidDeviceFormatter());
var infoCommand = new ShowDeviceInfoCommand(locator, new DeviceInfoFormatter());
var backupCommand = new BackupCommand(locator, backupStore);
var applyEffectCommand = new ApplyLedEffectCommand(locator, backupStore);
var testFrameCommand = new SendTestFrameCommand(locator);
var wiredTestFrameCommand = new SendWiredTestFrameCommand(locator);
var chaseCommand = new LedChaseCommand(locator);
var sweepCommand = new SweepCommand(locator);
var syncClockCommand = new SyncClockCommand(locator);
var screenHomeCommand = new ScreenHomeCommand(locator);
var screenTestInfoCommand = new ScreenTestInfoCommand(locator);
var keysShowCommand = new KeysShowCommand(locator, KnownLayouts.Ak820ProAnsi);
var macrosShowCommand = new MacrosShowCommand(locator, KnownLayouts.Ak820ProAnsi);
var macrosRewriteCommand = new MacrosRewriteCommand(locator, backupStore);
var macrosTestCommands = new MacrosTestCommands(locator, backupStore, KnownLayouts.Ak820ProAnsi);
var keysRewriteCommand = new KeysRewriteCommand(locator, backupStore);
var keysSetCommand = new KeysSetCommand(locator, backupStore, KnownLayouts.Ak820ProAnsi);
var keysRestoreCommand = new KeysRestoreCommand(locator, backupStore);
var screenTestUploadCommand = new ScreenTestUploadCommand(locator, new ScreenCollectionLocator(enumerator));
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
    { CommandName: "clock", Positionals: ["sync"] } when arguments.UsesOnly("--time", "--dongle", "--debug") =>
        await SyncClockAsync(),
    { CommandName: "screen", Positionals: ["test-pattern"] } when arguments.UsesOnly("--debug") =>
        await screenTestUploadCommand.ExecuteAsync([ScreenTestPattern.Create()], CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "macros", Positionals: ["add-test"] } when arguments.UsesOnly("--slot", "--dongle", "--debug")
        && int.TryParse(arguments.Values.GetValueOrDefault("--slot", "1"), out var testSlot) && testSlot is >= 0 and < 100 =>
        await macrosTestCommands.AddTestMacroAsync(testSlot, target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "macros", Positionals: ["restore", var macrosBackupPath] } when arguments.UsesOnly("--dongle", "--debug") =>
        await macrosTestCommands.RestoreMacrosAsync(macrosBackupPath, target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "keys", Positionals: ["bind-macro"] } when arguments.UsesOnly("--key", "--fn", "--macro", "--mode", "--count", "--dongle", "--debug")
        && arguments.Values.TryGetValue("--key", out var bindKey)
        && int.TryParse(arguments.Values.GetValueOrDefault("--macro"), out var bindMacro) && bindMacro is >= 0 and < 100
        && int.TryParse(arguments.Values.GetValueOrDefault("--mode", "0"), out var bindMode) && bindMode is >= 0 and <= 2
        && int.TryParse(arguments.Values.GetValueOrDefault("--count", "0"), out var bindCount) && bindCount is >= 0 and <= 255 =>
        await macrosTestCommands.BindMacroAsync(bindKey, arguments.Flags.Contains("--fn") ? Ak820Driver.Protocol.Keys.KeyLayer.Fn : Ak820Driver.Protocol.Keys.KeyLayer.Normal,
            bindMacro, bindMode, bindCount, target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "macros", Positionals: ["rewrite"] } when arguments.UsesOnly("--dongle", "--debug") =>
        await macrosRewriteCommand.ExecuteAsync(target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "macros", Positionals: ["show"] } when arguments.UsesOnly("--dongle", "--debug") =>
        await macrosShowCommand.ExecuteAsync(target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "keys", Positionals: ["show"] } when arguments.UsesOnly("--dongle", "--debug") =>
        await keysShowCommand.ExecuteAsync(target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "keys", Positionals: ["rewrite"] } when arguments.UsesOnly("--fn", "--dongle", "--debug") =>
        await keysRewriteCommand.ExecuteAsync(target, arguments.Flags.Contains("--fn") ? Ak820Driver.Protocol.Keys.KeyLayer.Fn : Ak820Driver.Protocol.Keys.KeyLayer.Normal, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "keys", Positionals: ["set"] } when arguments.UsesOnly("--key", "--to", "--dongle", "--debug")
        && arguments.Values.TryGetValue("--key", out var keyName) && arguments.Values.TryGetValue("--to", out var targetKeyName) =>
        await keysSetCommand.ExecuteAsync(keyName, targetKeyName, target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "keys", Positionals: ["restore", var keysBackupPath] } when arguments.UsesOnly("--fn", "--dongle", "--debug") =>
        await keysRestoreCommand.ExecuteAsync(keysBackupPath, arguments.Flags.Contains("--fn") ? Ak820Driver.Protocol.Keys.KeyLayer.Fn : Ak820Driver.Protocol.Keys.KeyLayer.Normal, target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "screen", Positionals: ["test-info"] } when arguments.UsesOnly("--dongle", "--debug") =>
        await screenTestInfoCommand.ExecuteAsync(target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "screen", Positionals: ["home"] } when arguments.UsesOnly("--debug") =>
        await screenHomeCommand.ExecuteAsync(CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "screen", Positionals: ["test-animation"] } when arguments.UsesOnly("--debug") =>
        await screenTestUploadCommand.ExecuteAsync(ScreenTestAnimation.Create(TimeSpan.FromMilliseconds(500)), CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token),
    { CommandName: "frame", Positionals: [] } when arguments.UsesOnly("--color", "--no-wait", "--hold", "--dongle", "--cable", "--debug") =>
        await SendTestFrameAsync(),
    { CommandName: "chase", Positionals: [] } when arguments.UsesOnly("--step-ms", "--keys", "--dongle", "--debug") =>
        await ChaseAsync(),
    { CommandName: "sweep", Positionals: [] } when arguments.UsesOnly("--fps", "--seconds", "--dongle", "--debug") =>
        await SweepAsync(),
    { CommandName: "music", Positionals: [] } when arguments.UsesOnly("--effect", "--fps", "--seconds", "--sensitivity", "--brightness", "--dongle", "--debug") =>
        await MusicAsync(),
    _ => PrintUsage(Console.Error),
};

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

async Task<int> SyncClockAsync()
{
    var clockTime = DateTime.Now;
    if (arguments.Values.TryGetValue("--time", out var timeText))
    {
        if (!TimeOnly.TryParseExact(timeText, "HH:mm", out var requestedTime))
        {
            Console.Out.WriteLine($"--time expects HH:mm, got '{timeText}'.");
            return 2;
        }

        clockTime = DateOnly.FromDateTime(clockTime).ToDateTime(requestedTime);
    }

    return await syncClockCommand.ExecuteAsync(clockTime, target, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token);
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
    var overCable = arguments.Flags.Contains("--cable");
    if (overCable == arguments.Flags.Contains("--dongle"))
    {
        Console.Out.WriteLine("Pass either --dongle (2.4G stream) or --cable (USB stream).");
        return 2;
    }

    if (overCable && arguments.Flags.Contains("--no-wait"))
    {
        Console.Out.WriteLine("--no-wait is for the dongle only: over the cable every chunk waits for its answer.");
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

    if (overCable)
    {
        return await wiredTestFrameCommand.ExecuteAsync(color, hold, CreatePacketLog(arguments, Console.Out), Console.Out, cancellation.Token);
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

    var packetLog = new RotatingFilePacketLog(Path.Combine(AppDataPaths.LogDirectory, "packets.log"));
    output.WriteLine($"Packet log: {packetLog.LogFilePath}");
    return packetLog;
}

static int PrintUsage(TextWriter output)
{
    output.WriteLine("AK820 Pro Driver diagnostics CLI");
    output.WriteLine();
    output.WriteLine("Usage:");
    output.WriteLine("  ak820 list [--all]                List devices and HID collections. Sends nothing.");
    output.WriteLine("  ak820 info [--dongle] [--debug]   Read device info. Read-only.");
    output.WriteLine("  ak820 backup [--dongle] [--debug] Save all stored settings to %APPDATA%\\AK820ProDriver\\backups. Read-only.");
    output.WriteLine("  ak820 effect set [--color RRGGBB] [--brightness 1-6] [--speed 1-6] [--dongle] [--debug]");
    output.WriteLine("                                    Back up, then change the LED effect and verify it.");
    output.WriteLine("  ak820 effect restore <backup.json> [--dongle] [--debug]");
    output.WriteLine("                                    Back up, then write the LED effect from a backup and verify it.");
    output.WriteLine("  ak820 clock sync [--time HH:mm] [--dongle] [--debug]");
    output.WriteLine("                                    Set the clock on the keyboard screen to the PC time or the given time.");
    output.WriteLine("  ak820 screen test-pattern [--debug]");
    output.WriteLine("                                    Over the cable, replace the screen picture with a color test image.");
    output.WriteLine("  ak820 macros show [--dongle] [--debug]");
    output.WriteLine("                                    Show the stored macros, their steps and the keys bound to them. Reads only.");
    output.WriteLine("  ak820 macros rewrite [--dongle] [--debug]");
    output.WriteLine("                                    Back up, then write the stored macros back unchanged and compare.");
    output.WriteLine("  ak820 macros add-test [--slot 1] [--dongle] [--debug]");
    output.WriteLine("                                    Back up, then store a macro that types \"hi\" in a free slot.");
    output.WriteLine("  ak820 macros restore BACKUP.json [--dongle] [--debug]");
    output.WriteLine("                                    Back up, then write the macros from a backup file.");
    output.WriteLine("  ak820 keys bind-macro --key NAME [--fn] --macro N [--mode 0|1|2] [--count N] [--dongle] [--debug]");
    output.WriteLine("                                    Back up, then put a macro on a key with a repeat mode.");
    output.WriteLine("  ak820 keys show [--dongle] [--debug]");
    output.WriteLine("                                    Show what every key does, with and without Fn. Reads only.");
    output.WriteLine("  ak820 keys rewrite [--fn] [--dongle] [--debug]");
    output.WriteLine("                                    Back up, then write the key table (or with --fn the Fn layer) back unchanged and compare.");
    output.WriteLine("  ak820 keys set --key NAME --to NAME [--dongle] [--debug]");
    output.WriteLine("                                    Back up, then make one key send another key, e.g. --key Caps --to Esc.");
    output.WriteLine("  ak820 keys restore BACKUP.json [--fn] [--dongle] [--debug]");
    output.WriteLine("                                    Back up, then write the key table (or with --fn the Fn layer) from a backup file.");
    output.WriteLine("  ak820 screen test-info [--dongle] [--debug]");
    output.WriteLine("                                    Send the driver's screen system info once: CPU 42% 55°, GPU 17% 48°, 21° outside.");
    output.WriteLine("  ak820 screen home [--debug]");
    output.WriteLine("                                    Over the cable, switch the screen to its home page (page 0).");
    output.WriteLine("  ak820 screen test-animation [--debug]");
    output.WriteLine("                                    Over the cable, replace the screen picture with digits 1-8, 500 ms each.");
    output.WriteLine("  ak820 frame --color RRGGBB --dongle [--no-wait] [--debug]");
    output.WriteLine("                                    Send one live frame, all keys one color. Writes no settings.");
    output.WriteLine("                                    --no-wait sends all chunks first, then lists the answers.");
    output.WriteLine("  ak820 frame --color RRGGBB --dongle --hold SECONDS [--debug]");
    output.WriteLine("                                    Repeat the frame every 50 ms for 1-10 seconds.");
    output.WriteLine("  ak820 frame --color RRGGBB --cable [--hold SECONDS] [--debug]");
    output.WriteLine("                                    The same over the USB cable (0x32); every chunk waits for its answer.");
    output.WriteLine("  ak820 chase --dongle [--keys Esc,F1,...] [--step-ms 300] [--debug]");
    output.WriteLine("                                    Light one key at a time, in layout order or the given order.");
    output.WriteLine("  ak820 sweep --dongle [--fps 30] [--seconds 5] [--debug]");
    output.WriteLine("                                    Slide a bar across the board and report the achieved FPS.");
    output.WriteLine("  ak820 music --dongle [--effect spectrum|bass|ripple|vu|sparkle] [--sensitivity 0.25-4] [--brightness 1-100]");
    output.WriteLine("              [--fps 30] [--seconds N] [--debug]");
    output.WriteLine("                                    Light the keyboard to what the PC plays. Ctrl+C stops.");
    output.WriteLine();
    output.WriteLine("  --dongle  use the 2.4 GHz dongle instead of the USB cable");
    output.WriteLine("  --debug   log every packet to %APPDATA%\\AK820ProDriver\\logs\\packets.log");
    return 2;
}
