using Fluent.RRA.Air.Core.Models;

namespace Fluent.RRA.Air.Core.Modules.GameInstallation;

/// <summary>Recognizes the local game client, reads config.ini and the installed game version.</summary>
public sealed class GameInstallationModule
{
    public bool IsSupportedExecutable(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return false;
        string name = Path.GetFileName(path);
        return name.Equals("YuanShen.exe", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("GenshinImpact.exe", StringComparison.OrdinalIgnoreCase);
    }

    public GameClientInfo? Inspect(string? path)
    {
        if (!IsSupportedExecutable(path)) return null;
        string executablePath = Path.GetFullPath(path!);
        string directory = Path.GetDirectoryName(executablePath)!;
        string executableName = Path.GetFileName(executablePath);
        bool isGlobalExe = executableName.Equals("GenshinImpact.exe", StringComparison.OrdinalIgnoreCase);
        bool hasCnLayout = File.Exists(Path.Combine(directory, "YuanShen.exe")) &&
                           Directory.Exists(Path.Combine(directory, "YuanShen_Data"));
        bool hasGlobalLayout = File.Exists(Path.Combine(directory, "GenshinImpact.exe")) &&
                               Directory.Exists(Path.Combine(directory, "GenshinImpact_Data"));
        bool hasConfig = File.Exists(Path.Combine(directory, "config.ini"));
        var (channel, subChannel, cps) = ReadConfigChannel(executablePath);
        GameClientKind clientKind = isGlobalExe
            ? GameClientKind.Global
            : channel == "14" || cps.Equals("bilibili", StringComparison.OrdinalIgnoreCase)
                ? GameClientKind.BilibiliChina
                : GameClientKind.OfficialChina;
        ServerKind effectiveServer = clientKind switch
        {
            GameClientKind.Global => ServerKind.Global,
            GameClientKind.BilibiliChina => ServerKind.BilibiliChina,
            _ => ServerKind.OfficialChina,
        };
        string? installedVersion = null;
        try { installedVersion = ReadInstalledVersion(directory); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException) { }
        return new GameClientInfo(
            executablePath,
            directory,
            executableName,
            clientKind,
            effectiveServer,
            channel,
            subChannel,
            cps,
            installedVersion,
            hasCnLayout,
            hasGlobalLayout,
            hasConfig);
    }

    public ServerKind DetectServerKind(string executablePath) =>
        Inspect(executablePath)?.EffectiveServer ?? ServerKind.OfficialChina;

    public string ReadInstalledVersion(string gameDirectory)
    {
        string config = Path.Combine(gameDirectory, "config.ini");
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
            string marker = Path.Combine(gameDirectory, dir, "Persistent", "ScriptVersion");
            if (!File.Exists(marker)) continue;
            string value = File.ReadAllText(marker).Trim();
            if (Version.TryParse(value, out _)) return value;
        }
        throw new InvalidDataException("无法动态读取本地游戏版本（game_version / ScriptVersion）。");
    }

    /// <summary>
    /// Reads the two version markers used by the maintenance card:
    /// config.ini game_version and &lt;Data&gt;\Persistent\ScriptVersion.
    /// </summary>
    public VersionIdentity ReadVersionIdentity(string? gameExecutablePath)
    {
        if (string.IsNullOrWhiteSpace(gameExecutablePath) || !File.Exists(gameExecutablePath))
            return new VersionIdentity(null, null, null, false, false, false);

        string executablePath = Path.GetFullPath(gameExecutablePath);
        string directory = Path.GetDirectoryName(executablePath)!;

        string? configVersion = null;
        try
        {
            string config = Path.Combine(directory, "config.ini");
            if (File.Exists(config))
            {
                foreach (string raw in File.ReadLines(config))
                {
                    string line = raw.Trim();
                    if (!line.StartsWith("game_version=", StringComparison.OrdinalIgnoreCase)) continue;
                    string value = line["game_version=".Length..].Trim();
                    configVersion = string.IsNullOrEmpty(value) ? null : value;
                    break;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

        string? scriptVersion = null;
        try
        {
            string dataDirectory = Path.GetFileName(executablePath).Equals("GenshinImpact.exe", StringComparison.OrdinalIgnoreCase)
                ? "GenshinImpact_Data"
                : "YuanShen_Data";
            string marker = Path.Combine(directory, dataDirectory, "Persistent", "ScriptVersion");
            if (File.Exists(marker))
            {
                string value = File.ReadAllText(marker).Trim();
                scriptVersion = string.IsNullOrEmpty(value) ? null : value;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

        bool configValid = Version.TryParse(configVersion, out Version? configParsed);
        bool scriptValid = Version.TryParse(scriptVersion, out Version? scriptParsed);
        bool consistent = true;
        if (configValid && scriptValid)
        {
            consistent = NormalizeVersion(configParsed!) == NormalizeVersion(scriptParsed!);
        }

        string? effective = null;
        if (configValid && scriptValid && !consistent) effective = null;
        else if (configValid) effective = configVersion;
        else if (scriptValid) effective = scriptVersion;

        return new VersionIdentity(configVersion, scriptVersion, effective, configValid, scriptValid, consistent);
    }

    private static Version NormalizeVersion(Version version) =>
        new(version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0));

    public string FormatChannelSummary(GameClientInfo info)
    {
        if (string.IsNullOrEmpty(info.Channel) && string.IsNullOrEmpty(info.SubChannel) && string.IsNullOrEmpty(info.Cps))
            return $"[配置] 当前入口 {info.ExecutableName}；未读取到 config.ini 的 [General] channel/sub_channel/cps。";
        return $"[配置] 当前入口 {info.ExecutableName}；config.ini channel={info.Channel} / sub_channel={info.SubChannel} / cps={info.Cps}。";
    }

    private static (string Channel, string SubChannel, string Cps) ReadConfigChannel(string gameExecutablePath)
    {
        string channel = "", subChannel = "", cps = "";
        try
        {
            string? directory = Path.GetDirectoryName(gameExecutablePath);
            string config = Path.Combine(directory ?? "", "config.ini");
            if (string.IsNullOrWhiteSpace(directory) || !File.Exists(config)) return (channel, subChannel, cps);
            bool inGeneral = false;
            foreach (string line in File.ReadLines(config))
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith('[') && trimmed.EndsWith(']'))
                {
                    inGeneral = trimmed.Equals("[General]", StringComparison.OrdinalIgnoreCase);
                    continue;
                }
                if (!inGeneral) continue;
                int equals = trimmed.IndexOf('=');
                if (equals <= 0) continue;
                string key = trimmed[..equals].Trim();
                string value = trimmed[(equals + 1)..].Trim();
                if (key.Equals("channel", StringComparison.OrdinalIgnoreCase)) channel = value;
                else if (key.Equals("sub_channel", StringComparison.OrdinalIgnoreCase)) subChannel = value;
                else if (key.Equals("cps", StringComparison.OrdinalIgnoreCase)) cps = value;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return (channel, subChannel, cps);
    }
}
