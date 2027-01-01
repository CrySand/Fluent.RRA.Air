using Fluent.RRA.Air.Core.Abstractions;
using Fluent.RRA.Air.Core.Models;

namespace Fluent.RRA.Air.Core.Infrastructure.Profiles;

/// <summary>Adapter that keeps the existing transactional Bilibili SDK installer behind a port.</summary>
public sealed class ChannelProfileService : IChannelProfileService
{
    public Task<ChannelProfileStatus> GetStatusAsync(CancellationToken cancellationToken = default) =>
        GameProfileInstaller.GetStatusAsync();

    public Task DownloadBilibiliSdkAsync() => GameProfileInstaller.DownloadBilibiliSdkAsync();

    public Task<ChannelChange> PrepareAsync(ServerKind target, string gameDirectory, CancellationToken cancellationToken = default) =>
        GameProfileInstaller.PrepareAsync((int)target, gameDirectory);

    public void Rollback(ChannelChange? change) => GameProfileInstaller.Rollback(change);

    public void Commit(ChannelChange? change) => GameProfileInstaller.Commit(change);
}
