using System.Text.Json;
using Fluent.RRA.Air.Core.Models;

namespace Fluent.RRA.Air.Core.Abstractions;

public interface IAirLog
{
    void Append(string text);
}

public interface IHostClient : IAsyncDisposable
{
    event Action<uint, string>? HostEvent;
    bool IsConnected { get; }
    int HelperProcessId { get; }
    Task StartHelperAsync();
    Task<JsonElement> SendAsync(string command, object payload, int timeoutMs = 60000);
    Task ShutdownAsync();
}

public interface IHostClientFactory
{
    IHostClient Create();
}

public interface IClientConverter
{
    Task ConvertClientAsync(
        string gameExecutablePath,
        string direction,
        Action<string>? progress,
        CancellationToken cancellationToken = default);
}

public interface IChannelProfileService
{
    Task<ChannelProfileStatus> GetStatusAsync(CancellationToken cancellationToken = default);
    Task DownloadBilibiliSdkAsync();
    Task<ChannelChange> PrepareAsync(ServerKind target, string gameDirectory, CancellationToken cancellationToken = default);
    void Rollback(ChannelChange? change);
    void Commit(ChannelChange? change);
}

public interface IVersionCheckProvider
{
    Task<GameVersionReport> CheckVersionAsync(string gameDirectory, CancellationToken cancellationToken = default);
}

public interface IAppUpdateProvider
{
    Task<AppUpdateRelease> GetLatestReleaseAsync(CancellationToken cancellationToken = default);
}
