using Ak820Driver.Core.Settings;

namespace Ak820Driver.Core.Tests.Settings;

public sealed class LegacyDataMigrationTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "ak820driver-migration-" + Guid.NewGuid().ToString("N"));

    private string LegacyRoot => Path.Combine(directory, "old");

    private string Root => Path.Combine(directory, "new");

    [Fact]
    public void Settings_and_backups_are_copied_and_the_old_folder_stays()
    {
        WriteFile(LegacyRoot, "settings.json", "old settings");
        WriteFile(LegacyRoot, "backups/first.json", "first backup");

        Assert.True(LegacyDataMigration.CopyIfNeeded(LegacyRoot, Root));

        Assert.Equal("old settings", ReadFile(Root, "settings.json"));
        Assert.Equal("first backup", ReadFile(Root, "backups/first.json"));
        Assert.Equal("old settings", ReadFile(LegacyRoot, "settings.json"));
        Assert.Equal("first backup", ReadFile(LegacyRoot, "backups/first.json"));
    }

    [Fact]
    public void Existing_settings_are_not_overwritten()
    {
        WriteFile(LegacyRoot, "settings.json", "old settings");
        WriteFile(Root, "settings.json", "new settings");

        Assert.False(LegacyDataMigration.CopyIfNeeded(LegacyRoot, Root));

        Assert.Equal("new settings", ReadFile(Root, "settings.json"));
    }

    [Fact]
    public void Backups_made_by_the_command_line_tools_first_do_not_block_the_copy()
    {
        WriteFile(LegacyRoot, "settings.json", "old settings");
        WriteFile(LegacyRoot, "backups/same.json", "old backup");
        WriteFile(Root, "backups/same.json", "new backup");

        Assert.True(LegacyDataMigration.CopyIfNeeded(LegacyRoot, Root));

        Assert.Equal("new backup", ReadFile(Root, "backups/same.json"));
    }

    [Fact]
    public void Nothing_happens_without_an_old_folder()
    {
        Assert.False(LegacyDataMigration.CopyIfNeeded(LegacyRoot, Root));
        Assert.False(Directory.Exists(Root));
    }

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static void WriteFile(string root, string relativePath, string content)
    {
        var path = Path.Combine(root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private static string ReadFile(string root, string relativePath) => File.ReadAllText(Path.Combine(root, relativePath));
}
