using System.Diagnostics.CodeAnalysis;
using Ak820Driver.Device.Backup;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Cli.Commands;

/// <summary>Reads the raw LED effect region from a backup file.</summary>
internal static class LedEffectBackupLoader
{
    public static bool TryLoad(string backupPath, TextWriter output, [NotNullWhen(true)] out LedEffect? effect)
    {
        effect = null;
        if (!File.Exists(backupPath))
        {
            output.WriteLine($"Backup not found: {backupPath}");
            return false;
        }

        var region = BackupStore.Load(backupPath).Regions
            .FirstOrDefault(candidate => candidate.Name == KeyboardMemoryRegions.LedEffect.Name);
        if (region is null)
        {
            output.WriteLine($"The backup has no {KeyboardMemoryRegions.LedEffect.Name} region: {backupPath}");
            return false;
        }

        effect = LedEffectCodec.Decode(Convert.FromHexString(region.DataHex));
        return true;
    }
}
