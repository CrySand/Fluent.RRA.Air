using Fluent.RRA.Air.Core.Abstractions;

namespace Fluent.RRA.Air.Core.Infrastructure.Host;

public sealed class HostClientFactory : IHostClientFactory
{
    private readonly string? baseDirectory;

    public HostClientFactory(string? baseDirectory = null)
    {
        this.baseDirectory = baseDirectory;
    }

    public IHostClient Create() => new HostIpcClient(baseDirectory);
}
