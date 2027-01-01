using Fluent.RRA.Air.Core.Abstractions;
using Fluent.RRA.Air.Core.Models;

namespace Fluent.RRA.Air.Core.Modules.GameMaintenance;

/// <summary>
/// Read-only version inspection. Actual game update/repair providers can be attached
/// behind this module without touching launch, display or server conversion.
/// </summary>
public sealed class GameMaintenanceModule
{
    private readonly GameInstallation.GameInstallationModule installation;
    private readonly IVersionCheckProvider versionProvider;

    public GameMaintenanceModule(
        GameInstallation.GameInstallationModule installation,
        IVersionCheckProvider versionProvider)
    {
        this.installation = installation;
        this.versionProvider = versionProvider;
    }

    /// <summary>
    /// Read-only local validation for the version card: checks the executable,
    /// config.ini/channel mapping and config/ScriptVersion consistency.
    /// </summary>
    public LocalValidationReport ValidateLocal(string? gameExecutablePath)
    {
        if (!installation.IsSupportedExecutable(gameExecutablePath))
            return new LocalValidationReport(false, "请先选择有效的游戏路径（YuanShen.exe 或 GenshinImpact.exe）。");
        var info = installation.Inspect(gameExecutablePath)!;
        var identity = installation.ReadVersionIdentity(gameExecutablePath);
        var reasons = new List<string>();

        if (!info.HasConfig) reasons.Add("未找到 config.ini");
        else if (!identity.ConfigValid) reasons.Add("config.ini 的 game_version 缺失或无效");
        if (identity.ScriptVersion is not null && !identity.ScriptValid) reasons.Add("游戏脚本版本 ScriptVersion 无效");
        if (identity.ConfigValid && identity.ScriptValid && !identity.Consistent)
            reasons.Add("config.ini 与 ScriptVersion 版本不一致");
        if (!info.HasCnLayout && !info.HasGlobalLayout)
            reasons.Add("未找到客户端数据目录（YuanShen_Data / GenshinImpact_Data）");

        bool isGlobal = info.ExecutableName.Equals("GenshinImpact.exe", StringComparison.OrdinalIgnoreCase);
        bool channelValid = isGlobal
            ? info.Channel == "1" && info.SubChannel == "0"
            : (info.Channel == "1" && info.SubChannel == "1") ||
              (info.Channel == "14" && info.SubChannel == "0");
        if (!channelValid)
            reasons.Add($"客户端渠道为 {info.Channel}/{info.SubChannel}，需要国服官服 1/1、B服 14/0 或国际服 1/0");

        if (reasons.Count == 0)
        {
            string version = identity.EffectiveVersion ?? "未知";
            return new LocalValidationReport(true,
                $"客户端基础校验通过：{info.ExecutableName} · 渠道 {info.Channel}/{info.SubChannel} · 本地版本 {version}。",
                identity.EffectiveVersion);
        }

        return new LocalValidationReport(false,
            "本地校验未通过：" + string.Join("；", reasons) + "。",
            identity.EffectiveVersion);
    }

    public async Task<GameVersionReport> CheckVersionAsync(
        string? gameExecutablePath,
        CancellationToken cancellationToken = default)
    {
        if (!installation.IsSupportedExecutable(gameExecutablePath))
            throw new InvalidOperationException("请先选择有效的游戏路径。");
        var info = installation.Inspect(gameExecutablePath)
            ?? throw new InvalidOperationException("请先选择有效的游戏路径。");
        if (string.IsNullOrWhiteSpace(info.InstalledVersion))
            throw new InvalidDataException("无法读取本地游戏版本，请确认游戏目录完整。");
        return await versionProvider.CheckVersionAsync(info.Directory, cancellationToken).ConfigureAwait(false);
    }
}
