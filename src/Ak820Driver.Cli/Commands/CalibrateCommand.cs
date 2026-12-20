using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;

namespace Ak820Driver.Cli.Commands;

/// <summary>The channel whose correction is being chosen.</summary>
internal enum CalibrationChannel
{
    Red,
    Blue,
}

/// <summary>What <c>ak820 calibrate</c> shows.</summary>
/// <param name="Channel">The channel that varies from key to key.</param>
/// <param name="RedGamma">Red gamma already chosen; used while blue varies.</param>
/// <param name="Level">Brightness of the dim keys, 0..1.</param>
/// <param name="Duration">How long to keep the pattern lit.</param>
internal sealed record CalibrationOptions(CalibrationChannel Channel, double RedGamma, double Level, TimeSpan Duration);

/// <summary>
/// Implements <c>ak820 calibrate</c>: shows dim mixed colors with a different correction on each
/// number key, so the best one can be picked by eye. Writes no settings.
/// </summary>
internal sealed class CalibrateCommand(ControlCollectionLocator locator)
{
    private const double GammaStep = 0.07;
    private static readonly RgbColor Yellow = new(0xFF, 0xFF, 0x00);
    private static readonly RgbColor Purple = new(0xFF, 0x00, 0xFF);
    private static readonly RgbColor Turquoise = new(0x00, 0xFF, 0xFF);
    private static readonly string[] NumberRow = ["1 !", "2 @", "3 #", "4 $", "5 %", "6 ^", "7 &", "8 *", "9 (", "0 )"];
    private static readonly string[] LetterRow = ["Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P"];
    private static readonly string[] NumberRowReference = ["F1", "F2", "F3", "F4"];
    private static readonly string[] LetterRowReference = ["F9", "F10", "F11", "F12"];

    public async Task<int> ExecuteAsync(
        KeyboardLayout layout, CalibrationOptions options, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        try
        {
            using var connection = await LiveStreamOpener.OpenAsync(locator, packetLog, output, cancellationToken);
            if (connection is null)
            {
                return 1;
            }

            var frame = RenderPattern(layout, options);
            PrintLegend(layout, options, frame, output);
            var statistics = await LiveFrameLoop.HoldAsync(connection.Client, frame, options.Duration, cancellationToken);
            output.WriteLine($"Done: {statistics}.");
            return 0;
        }
        catch (OperationCanceledException)
        {
            return 0;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            output.WriteLine($"Failed: {exception.Message}");
            return 1;
        }
    }

    private static RgbColor[] RenderPattern(KeyboardLayout layout, CalibrationOptions options)
    {
        var colors = new RgbColor[layout.Keys.Count];
        var numberRowColor = NumberRowColor(options.Channel);
        Array.ForEach(NumberRowReference, name => colors[layout.IndexOf(name)] = numberRowColor);
        Array.ForEach(LetterRowReference, name => colors[layout.IndexOf(name)] = Purple);

        for (var variant = 0; variant < NumberRow.Length; variant++)
        {
            var correction = CorrectionFor(variant, options);
            colors[layout.IndexOf(NumberRow[variant])] = correction.Apply(numberRowColor.Scale(options.Level));
            colors[layout.IndexOf(LetterRow[variant])] = correction.Apply(Purple.Scale(options.Level));
        }

        return colors;
    }

    private static RgbColor NumberRowColor(CalibrationChannel channel) =>
        channel == CalibrationChannel.Red ? Yellow : Turquoise;

    private static LedColorCorrection CorrectionFor(int variant, CalibrationOptions options)
    {
        var gamma = 1 - variant * GammaStep;
        return options.Channel == CalibrationChannel.Red
            ? new LedColorCorrection(gamma, 1)
            : new LedColorCorrection(options.RedGamma, gamma);
    }

    private static void PrintLegend(KeyboardLayout layout, CalibrationOptions options, RgbColor[] frame, TextWriter output)
    {
        var numberRowColorName = options.Channel == CalibrationChannel.Red ? "yellow" : "turquoise";
        output.WriteLine($"F1-F4: full {numberRowColorName}, F9-F12: full purple.");
        output.WriteLine($"1-0: dim {numberRowColorName}, Q-P: dim purple. The correction grows from left to right.");
        for (var variant = 0; variant < NumberRow.Length; variant++)
        {
            var correction = CorrectionFor(variant, options);
            output.WriteLine(FormattableString.Invariant(
                $"  key {NumberRow[variant][0]}: red gamma {correction.RedGamma:F2}, blue gamma {correction.BlueGamma:F2}  ")
                + $"{frame[layout.IndexOf(NumberRow[variant])]} / {frame[layout.IndexOf(LetterRow[variant])]}");
        }
    }
}
