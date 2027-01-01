using System.Text.Json;
using Fluent.RRA.Air.Core.Abstractions;
using Fluent.RRA.Air.Core.Models;

namespace Fluent.RRA.Air.Core.Modules.Launch;

/// <summary>Owns the Helper session lifecycle, start/poll/stop and natural game-exit detection.</summary>
public sealed class GameLaunchModule : IAsyncDisposable
{
    private readonly IHostClientFactory hostFactory;
    private readonly GameInstallation.GameInstallationModule installation;
    private readonly IAirLog log;
    private readonly TimeSpan pollInterval;
    private readonly object gate = new();
    private IHostClient? host;
    private CancellationTokenSource? sessionCts;
    private Task? pollTask;
    private bool starting;
    private bool running;
    private bool disposed;
    private int helperPid;
    private int gamePid;
    private long generation;

    public GameLaunchModule(
        IHostClientFactory hostFactory,
        GameInstallation.GameInstallationModule installation,
        IAirLog log,
        TimeSpan? pollInterval = null)
    {
        this.hostFactory = hostFactory;
        this.installation = installation;
        this.log = log;
        this.pollInterval = pollInterval ?? TimeSpan.FromMilliseconds(300);
    }

    public bool IsRunning { get { lock (gate) return running; } }
    public bool IsStarting { get { lock (gate) return starting; } }
    public int HelperProcessId { get { lock (gate) return helperPid; } }
    public int GameProcessId { get { lock (gate) return gamePid; } }

    public event Action? SessionEnded;

    public async Task<LaunchResult> LaunchAsync(LaunchRequest request, CancellationToken cancellationToken = default)
    {
        lock (gate)
        {
            if (disposed) return new LaunchResult(LaunchResultCode.Busy, "应用正在关闭。");
            if (running || starting) return new LaunchResult(LaunchResultCode.Busy, "启动流程正在进行中。");
            starting = true;
        }

        IHostClient? client = null;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!installation.IsSupportedExecutable(request.GamePath))
            {
                const string message = "请先选择有效的游戏路径（YuanShen.exe 或 GenshinImpact.exe）。";
                log.Append("[启动] " + message);
                lock (gate) { starting = false; helperPid = 0; gamePid = 0; }
                return new LaunchResult(LaunchResultCode.InvalidPath, message);
            }

            client = hostFactory.Create();
            client.HostEvent += OnHostEvent;
            await client.StartHelperAsync().ConfigureAwait(false);
            log.Append($"[Helper] 已连接，PID={client.HelperProcessId}");

            var response = await client.SendAsync("start", new
            {
                gamePath = request.GamePath,
                serverKind = (int)request.Server,
                windowMode = (int)request.WindowMode,
                width = request.Width,
                height = request.Height,
                overrideResolution = request.OverrideResolution,
            }, 60000).ConfigureAwait(false);
            int result = response.GetProperty("result").GetInt32();
            if (result != 0)
            {
                log.Append($"[Host] Start 返回 {result}；游戏未启动。");
                await CleanupClientAsync(client).ConfigureAwait(false);
                client = null;
                lock (gate) { starting = false; running = false; helperPid = 0; gamePid = 0; }
                return new LaunchResult(LaunchResultCode.HostStartFailed, DescribeHostStart(result), result);
            }

            int initialPid = 0;
            try
            {
                var poll = await client.SendAsync("poll", new { }, 5000).ConfigureAwait(false);
                if (poll.GetProperty("result").GetInt32() == 0)
                    initialPid = (int)poll.GetProperty("data").GetProperty("processId").GetUInt32();
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or KeyNotFoundException or FormatException or TimeoutException or OperationCanceledException)
            {
                // The session is alive even if the first status sample was not available.
            }

            var cts = new CancellationTokenSource();
            long sessionGeneration;
            lock (gate)
            {
                if (disposed)
                {
                    cts.Dispose();
                    throw new OperationCanceledException();
                }
                host = client;
                sessionCts = cts;
                running = true;
                starting = false;
                helperPid = client.HelperProcessId;
                gamePid = initialPid;
                sessionGeneration = ++generation;
                pollTask = Task.Run(() => PollLoopAsync(client, cts.Token, sessionGeneration));
            }
            return new LaunchResult(
                LaunchResultCode.Success,
                "游戏已启动",
                0,
                client.HelperProcessId,
                initialPid);
        }
        catch (OperationCanceledException)
        {
            if (client is not null) await CleanupClientAsync(client).ConfigureAwait(false);
            lock (gate) { starting = false; running = false; helperPid = 0; gamePid = 0; }
            return new LaunchResult(LaunchResultCode.Cancelled, "启动已取消。");
        }
        catch (Exception ex)
        {
            log.Append($"[启动] Helper 未连接或启动失败：{ex.GetType().Name}: {ex.Message}");
            if (client is not null) await CleanupClientAsync(client).ConfigureAwait(false);
            lock (gate) { starting = false; running = false; helperPid = 0; gamePid = 0; }
            return new LaunchResult(LaunchResultCode.HelperStartFailed, ex.Message);
        }
    }

    public async Task StopAsync(bool terminate = true, string reason = "用户请求结束游戏")
    {
        IHostClient? client;
        lock (gate) client = host;
        if (client is null) return;
        await FinishSessionAsync(client, terminate, reason, raiseEvent: true).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
        }
        IHostClient? client;
        lock (gate) client = host;
        if (client is not null)
            await FinishSessionAsync(client, terminate: false, reason: "Fluent.RRA Air 关闭", raiseEvent: false).ConfigureAwait(false);
    }

    private async Task PollLoopAsync(IHostClient client, CancellationToken token, long sessionGeneration)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(pollInterval, token).ConfigureAwait(false);
                JsonElement response;
                try
                {
                    response = await client.SendAsync("poll", new { }, 5000).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.Append($"[IPC] 轮询失败：{ex.GetType().Name}: {ex.Message}");
                    await FinishSessionAsync(client, terminate: false, reason: "", raiseEvent: true).ConfigureAwait(false);
                    return;
                }

                if (response.GetProperty("result").GetInt32() != 0) continue;
                var data = response.GetProperty("data");
                bool alive = data.GetProperty("processAlive").GetUInt32() != 0;
                uint pid = data.GetProperty("processId").GetUInt32();
                lock (gate)
                {
                    if (sessionGeneration != generation) return;
                    if (alive && gamePid != (int)pid) gamePid = (int)pid;
                }
                if (!alive)
                {
                    log.Append($"[Host] 检测到游戏进程 PID={pid} 已退出。");
                    await FinishSessionAsync(client, terminate: false, reason: "", raiseEvent: true).ConfigureAwait(false);
                    return;
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (IOException) { }
        catch (InvalidOperationException) { }
    }

    private async Task FinishSessionAsync(IHostClient client, bool terminate, string reason, bool raiseEvent)
    {
        lock (gate)
        {
            if (!ReferenceEquals(host, client)) return;
            host = null;
            running = false;
            starting = false;
            var cts = sessionCts;
            sessionCts = null;
            pollTask = null;
            generation++;
            try { cts?.Cancel(); } catch { }
            cts?.Dispose();
        }

        client.HostEvent -= OnHostEvent;
        try
        {
            if (client.IsConnected)
                await client.SendAsync("stop", new { terminate, reason }, 10000).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            log.Append($"[IPC] stop 失败：{ex.GetType().Name}: {ex.Message}");
        }

        try
        {
            await client.ShutdownAsync().ConfigureAwait(false);
            if (raiseEvent) log.Append("[Helper] 游戏会话结束，Helper 已退出。");
        }
        catch (Exception ex)
        {
            log.Append("[Helper] 关闭时出现可忽略清理错误：" + ex.Message);
        }

        lock (gate) { helperPid = 0; gamePid = 0; }
        if (raiseEvent)
        {
            log.Append("[会话] 已停止。");
            SessionEnded?.Invoke();
        }
    }

    private async Task CleanupClientAsync(IHostClient client)
    {
        client.HostEvent -= OnHostEvent;
        try { await client.ShutdownAsync().ConfigureAwait(false); } catch { }
    }

    private void OnHostEvent(uint kind, string text)
    {
        if (kind == 1 && !string.IsNullOrEmpty(text)) log.Append(text);
    }

    private static string DescribeHostStart(int result) => result switch
    {
        2 => "Host 正忙（游戏会话仍在运行）",
        3 => "目标客户端可执行文件不存在",
        4 => "所选渠道与目标客户端可执行文件不匹配",
        5 => "config.ini 读取、备份或写入失败",
        _ => $"Host 返回错误 {result}",
    };
}
