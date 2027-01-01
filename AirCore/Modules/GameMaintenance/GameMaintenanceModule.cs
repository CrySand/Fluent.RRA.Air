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
