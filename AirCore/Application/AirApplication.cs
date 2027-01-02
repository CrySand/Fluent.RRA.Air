using Fluent.RRA.Air.Core.Abstractions;
using Fluent.RRA.Air.Core.Infrastructure.Conversion;
using Fluent.RRA.Air.Core.Infrastructure.Host;
using Fluent.RRA.Air.Core.Infrastructure.Profiles;
using Fluent.RRA.Air.Core.Infrastructure.Updates;
using Fluent.RRA.Air.Core.Models;
using Fluent.RRA.Air.Core.Modules.AppUpdate;
using Fluent.RRA.Air.Core.Modules.Backup;
using Fluent.RRA.Air.Core.Modules.Diagnostics;
using Fluent.RRA.Air.Core.Modules.Display;
using Fluent.RRA.Air.Core.Modules.GameInstallation;
using Fluent.RRA.Air.Core.Modules.GameMaintenance;
using Fluent.RRA.Air.Core.Modules.Launch;
using Fluent.RRA.Air.Core.Modules.ServerConversion;
using Fluent.RRA.Air.Core.Settings;

namespace Fluent.RRA.Air.Core.Application;

/// <summary>
/// Composition root for the backend modules. The WinUI layer talks only to this
/// facade and never parses INI/JSON, talks to the pipe or launches child tools.
/// </summary>
public sealed class AirApplication : IAsyncDisposable
{
    public SettingsStore SettingsStore { get; }
    public LauncherSettings Settings { get; }
    public AppLogBuffer Log { get; }
    public GameInstallationModule Installation { get; }
    public DisplayModule Display { get; }
    public GameLaunchModule Launch { get; }
    public ServerConversionModule ServerConversion { get; }
    public GameMaintenanceModule Maintenance { get; }
    public BackupModule Backup { get; }
    public AppUpdateModule AppUpdate { get; }

    public AirApplication(
        string? settingsFilePath = null,
        IHostClientFactory? hostFactory = null,
        IClientConverter? converter = null,
        IChannelProfileService? profileService = null,
        IVersionCheckProvider? versionProvider = null,
        IAppUpdateProvider? updateProvider = null)
    {
        Log = new AppLogBuffer();
        SettingsStore = new SettingsStore(settingsFilePath);
        Settings = SettingsStore.Load(out string? warning);
        if (!string.IsNullOrWhiteSpace(warning)) Log.Append(warning!);

        Installation = new GameInstallationModule();
        Display = new DisplayModule();

        var host = hostFactory ?? new HostClientFactory();
        var meta = new MetaServiceClient();
        var converterService = converter ?? meta;
        var versionService = versionProvider ?? meta;
        var profile = profileService ?? new ChannelProfileService();

        Launch = new GameLaunchModule(host, Installation, Log);
        ServerConversion = new ServerConversionModule(host, converterService, profile, Installation, Log);
        Maintenance = new GameMaintenanceModule(Installation, versionService);
        Backup = new BackupModule();
        AppUpdate = new AppUpdateModule(updateProvider ?? new GitHubUpdateClient());
    }

    public void SaveSettings()
    {
        SettingsStore.Save(Settings, out string? warning);
        if (!string.IsNullOrWhiteSpace(warning)) Log.Append(warning!);
    }

    public GameClientInfo? InspectClient() => Installation.Inspect(Settings.GamePath);

    public string? FormatCurrentChannelSummary()
    {
        var info = InspectClient();
        return info is null ? null : Installation.FormatChannelSummary(info);
    }

    public void AppendCurrentChannelSummary(string? gameExecutablePath)
    {
        if (string.IsNullOrWhiteSpace(gameExecutablePath) || !File.Exists(gameExecutablePath)) return;
        var info = Installation.Inspect(gameExecutablePath);
        if (info is not null) Log.Append(Installation.FormatChannelSummary(info));
    }

    public LaunchRequest BuildLaunchRequest()
    {
        var profile = Display.FromSettings(Settings);
        return new LaunchRequest(
            Settings.GamePath,
            (ServerKind)Settings.ServerIndex,
            (WindowMode)profile.WindowMode,
            profile.OverrideResolution,
            (int)profile.Width,
            (int)profile.Height);
    }

    public Task<LaunchResult> LaunchGameAsync(CancellationToken cancellationToken = default) =>
        Launch.LaunchAsync(BuildLaunchRequest(), cancellationToken);

    public Task StopGameAsync(bool terminate = true, string reason = "用户请求结束游戏") =>
        Launch.StopAsync(terminate, reason);

    public Task<ServerConversionResult> ConvertServerAsync(
        ServerKind target,
        string branch,
        IProgress<ServerConversionProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var request = new ServerConversionRequest(
            Settings.GamePath,
            target,
            ServerCatalog.NormalizeBranch(branch));
        return ServerConversion.ConvertAsync(request, progress, cancellationToken);
    }

    public void ApplyServerConversion(ServerConversionResult result)
    {
        if (!result.Success) return;
        Settings.ServerIndex = (int)result.TargetServer;
        Settings.ServerBranch = result.TargetServer == ServerKind.Auto ? "auto" : result.TargetBranch;
        if (!string.IsNullOrWhiteSpace(result.TargetExecutablePath))
            Settings.GamePath = result.TargetExecutablePath;
        SaveSettings();
    }

    public Task<GameVersionReport> CheckVersionAsync(CancellationToken cancellationToken = default) =>
        Maintenance.CheckVersionAsync(Settings.GamePath, cancellationToken);

    public Task<AppUpdateCheckResult> CheckAppUpdateAsync(CancellationToken cancellationToken = default) =>
        AppUpdate.CheckAsync(cancellationToken);

    public Task DownloadServerProfileAsync() => ServerConversion.DownloadBilibiliSdkAsync();

    public ValueTask DisposeAsync() => Launch.DisposeAsync();
}
