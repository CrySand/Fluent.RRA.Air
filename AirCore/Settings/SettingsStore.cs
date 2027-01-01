using System.Text.Json;

namespace Fluent.RRA.Air.Core.Settings;

/// <summary>Loads and saves the legacy-compatible settings file at the original path.</summary>
public sealed class SettingsStore
{
    public string FilePath { get; }

    public SettingsStore(string? filePath = null)
    {
        FilePath = string.IsNullOrWhiteSpace(filePath) ? LauncherSettings.DefaultFilePath : Path.GetFullPath(filePath);
    }

    public LauncherSettings Load(out string? warning)
    {
        warning = null;
        try
        {
            if (File.Exists(FilePath))
            {
                var loaded = JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(FilePath));
                if (loaded is not null)
                {
                    loaded.Normalize();
                    return loaded;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            warning = $"读取设置失败，使用默认值：{ex.Message}";
        }
        return new LauncherSettings();
    }

    public void Save(LauncherSettings settings, out string? warning)
    {
        warning = null;
        try
        {
            settings.Normalize();
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            warning = $"保存设置失败：{ex.Message}";
        }
    }
}
