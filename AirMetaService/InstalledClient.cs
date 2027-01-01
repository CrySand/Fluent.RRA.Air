namespace Fluent.RRA.Air.Meta;

internal static class InstalledClient
{
    public static string DetectRegion(string game)
    {
        if (File.Exists(Path.Combine(game, "GenshinImpact.exe"))) return "os";
        if (File.Exists(Path.Combine(game, "YuanShen.exe"))) return "cn";
        throw new InvalidDataException("未找到 YuanShen.exe 或 GenshinImpact.exe，无法识别客户端。");
    }

    public static string ReadInstalledVersion(string game)
    {
        string config = Path.Combine(game, "config.ini");
        if (File.Exists(config))
        {
            foreach (string raw in File.ReadLines(config))
            {
                string line = raw.Trim();
                if (!line.StartsWith("game_version=", StringComparison.OrdinalIgnoreCase)) continue;
                string value = line["game_version=".Length..].Trim();
                if (!Version.TryParse(value, out _)) throw new InvalidDataException("config.ini game_version 无效: " + value);
                return value;
            }
        }
        foreach (string dir in new[] { "YuanShen_Data", "GenshinImpact_Data" })
        {
            string marker = Path.Combine(game, dir, "Persistent", "ScriptVersion");
            if (!File.Exists(marker)) continue;
            string value = File.ReadAllText(marker).Trim();
            if (Version.TryParse(value, out _)) return value;
        }
        throw new InvalidDataException("无法动态读取本地游戏版本（game_version / ScriptVersion）。");
    }
}
