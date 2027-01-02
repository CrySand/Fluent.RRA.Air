namespace Fluent.RRA.Air.Core.Models;

public static class AirVersion
{
    public const string Current = "0.2.3";
}

public enum ServerKind
{
    Auto = 0,
    OfficialChina = 1,
    BilibiliChina = 2,
    Global = 3,
}

public enum WindowMode
{
    Keep = 0,
    Windowed = 1,
    Borderless = 2,
    Fullscreen = 3,
    ExclusiveFullscreen = 4,
}

public enum GameClientKind
{
    OfficialChina = 0,
    BilibiliChina = 1,
    Global = 2,
}

public enum LaunchResultCode
{
    Success = 0,
    InvalidPath = 1,
    Busy = 2,
    HelperStartFailed = 3,
    HostStartFailed = 4,
    Cancelled = 5,
    Unknown = 100,
}

public sealed record WindowModeOption(WindowMode Mode, string LabelKey);
public sealed record ResolutionPreset(string Label, double Width, double Height);
public sealed record DisplayProfile(int WindowMode, bool OverrideResolution, double Width, double Height);

public sealed record ServerOption(
    ServerKind Kind,
    string Id,
    string ChoiceLabelKey,
    string DisplayLabelKey,
    bool Enabled,
    string Reason = "");

public sealed record GameClientInfo(
    string ExecutablePath,
    string Directory,
    string ExecutableName,
    GameClientKind ClientKind,
    ServerKind EffectiveServer,
    string Channel,
    string SubChannel,
    string Cps,
    string? InstalledVersion,
    bool HasCnLayout,
    bool HasGlobalLayout,
    bool HasConfig);

public sealed record LaunchRequest(
    string GamePath,
    ServerKind Server,
    WindowMode WindowMode,
    bool OverrideResolution,
    int Width,
    int Height);

public sealed record LaunchResult(
    LaunchResultCode Code,
    string Message,
    int HostResult = 0,
    int HelperProcessId = 0,
    int GameProcessId = 0)
{
    public bool Success => Code == LaunchResultCode.Success;
}

public sealed record ServerConversionRequest(
    string GameExecutablePath,
    ServerKind TargetServer,
    string TargetBranch);

public enum ServerConversionOutcome
{
    Success,
    Cancelled,
    Failed,
}

public enum ServerConversionStage
{
    Preparing,
    ConvertingClient,
    InstallingChannel,
    WritingConfig,
    Completed,
    Failed,
    Cancelled,
}

public sealed record ServerConversionProgress(
    ServerConversionStage Stage,
    double Percent,
    string Message,
    string? Detail = null,
    string? Log = null);

public sealed record ServerConversionResult(
    ServerConversionOutcome Outcome,
    ServerKind TargetServer,
    string TargetBranch,
    string TargetExecutablePath,
    string Message,
    string? Error = null)
{
    public bool Success => Outcome == ServerConversionOutcome.Success;
    public bool Cancelled => Outcome == ServerConversionOutcome.Cancelled;
}

public sealed record ChannelProfileStatus(
    string Revision,
    string Version,
    string State,
    long ArchiveBytes,
    bool Ready,
    bool GlobalConversionAvailable,
    string GlobalConversionReason);

public sealed class ChannelChange
{
    public List<(string Original, string Backup)> Backups { get; } = [];
    public List<string> Installed { get; } = [];
}

public sealed record GameVersionReport(
    string InstalledVersion,
    string ClientRegion,
    string? LatestCn,
    string? LatestOs,
    bool IsLatest,
    bool HasUpdate,
    bool PublishedCn,
    bool PublishedOs,
    bool CanConvertBetweenRegions,
    string? Warning = null);

public sealed record VersionIdentity(
    string? ConfigVersion,
    string? ScriptVersion,
    string? EffectiveVersion,
    bool ConfigValid,
    bool ScriptValid,
    bool Consistent);

public sealed record LocalValidationReport(
    bool Success,
    string Message,
    string? Version = null);

public sealed record BackupEntry(string Kind, string Path, DateTime? Timestamp, long SizeBytes);
public sealed record BackupInventory(string ConfigBackupDirectory, string ConversionBackupRoot, IReadOnlyList<BackupEntry> Entries);

public sealed record AppUpdateRelease(string TagName, string ReleaseUrl);

public sealed record AppUpdateCheckResult(
    bool Success,
    string CurrentVersion,
    string? LatestVersion,
    bool UpdateAvailable,
    string ReleaseUrl,
    string RepositoryUrl,
    string? ErrorMessage = null);
