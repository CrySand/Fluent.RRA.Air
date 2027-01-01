using Fluent.RRA.Air.Core.Models;

namespace Fluent.RRA.Air.Core.Modules.Backup;

/// <summary>Read-only inventory of config backups and client-conversion backups.</summary>
public sealed class BackupModule
{
    public BackupInventory Inspect(string baseDirectory)
    {
        string configDirectory = Path.Combine(baseDirectory, "backups");
        string conversionRoot = Path.Combine(baseDirectory, "game-profiles", "client-diff", "genshin");
        var entries = new List<BackupEntry>();
        if (Directory.Exists(configDirectory))
        {
            foreach (string file in Directory.EnumerateFiles(configDirectory, "*.bak"))
            {
                try
                {
                    var info = new FileInfo(file);
                    entries.Add(new BackupEntry("config", file, info.LastWriteTime, info.Length));
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
        if (Directory.Exists(conversionRoot))
        {
            foreach (string direction in Directory.EnumerateDirectories(conversionRoot))
            {
                string backupRoot = Path.Combine(direction, "backups");
                if (!Directory.Exists(backupRoot)) continue;
                foreach (string directory in Directory.EnumerateDirectories(backupRoot))
                {
                    try
                    {
                        long bytes = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
                            .Sum(path => new FileInfo(path).Length);
                        entries.Add(new BackupEntry(
                            "client-conversion",
                            directory,
                            Directory.GetLastWriteTime(directory),
                            bytes));
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
        return new BackupInventory(
            configDirectory,
            conversionRoot,
            entries.OrderByDescending(e => e.Timestamp).ToArray());
    }
}
