using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;

using Fluent.RRA.Air.Core.Abstractions;

namespace Fluent.RRA.Air.Core.Infrastructure.Host;

/// <summary>GUI side of the metadata-only JSON-lines pipe to the Air helper.</summary>
public sealed class HostIpcClient : IHostClient, IAsyncDisposable
{
    private readonly string baseDirectory;
    private readonly CancellationTokenSource lifetime = new();
    private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonElement>> pending = new();
    private readonly SemaphoreSlim writeGate = new(1, 1);
    private NamedPipeClientStream? pipe;
    private StreamReader? reader;
    private StreamWriter? writer;
    private Process? helper;
    private Task? readLoop;
    private int nextId;
    private int disposed;

    public HostIpcClient(string? baseDirectory = null)
    {
        this.baseDirectory = string.IsNullOrWhiteSpace(baseDirectory) ? AppContext.BaseDirectory : baseDirectory;
    }

    public event Action<uint, string>? HostEvent;
    public bool IsConnected => pipe?.IsConnected == true;
    public int HelperProcessId => helper?.Id ?? 0;

    public async Task StartHelperAsync()
    {
        if (IsConnected) return;
        var helperPath = Path.Combine(baseDirectory, "Fluent.RRA.Air.Helper.exe");
        if (!File.Exists(helperPath))
            throw new FileNotFoundException("Fluent.RRA Air Helper 不存在", helperPath);

        var pipeName = "Fluent.RRA.Air.Host." + Guid.NewGuid().ToString("N");
        var startInfo = new ProcessStartInfo(helperPath)
        {
            Arguments = $"--pipe {pipeName}",
            WorkingDirectory = baseDirectory,
            UseShellExecute = true,
            Verb = "runas",
        };
        helper = Process.Start(startInfo) ?? throw new InvalidOperationException("无法启动 Fluent.RRA Air Helper");

        pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (true)
        {
            try
            {
                await pipe.ConnectAsync(300, lifetime.Token);
                break;
            }
            catch (TimeoutException)
            {
                if (helper.HasExited)
                    throw new InvalidOperationException($"Fluent.RRA Air Helper 已退出（{helper.ExitCode}）");
                if (DateTime.UtcNow > deadline)
                    throw new TimeoutException("等待 Fluent.RRA Air Helper 管道超时");
            }
        }
        reader = new StreamReader(pipe, new UTF8Encoding(false), false, 65536, leaveOpen: true);
        writer = new StreamWriter(pipe, new UTF8Encoding(false), 65536, leaveOpen: true) { AutoFlush = true, NewLine = "\n" };
        readLoop = Task.Run(ReadLoopAsync);
        var hello = await SendAsync("hello", new { });
        if (hello.GetProperty("result").GetInt32() != 0)
            throw new InvalidOperationException("Fluent.RRA Air Helper hello 失败");
    }

    private async Task ReadLoopAsync()
    {
        try
        {
            while (!lifetime.IsCancellationRequested && reader is not null)
            {
                var line = await reader.ReadLineAsync(lifetime.Token);
                if (line is null) break;
                using var document = JsonDocument.Parse(line);
                var root = document.RootElement;
                if (!root.TryGetProperty("type", out var typeValue)) continue;
                var type = typeValue.GetString();
                if (type == "response" && root.TryGetProperty("id", out var idValue))
                {
                    if (pending.TryRemove(idValue.GetInt32(), out var completion))
                        completion.TrySetResult(root.Clone());
                }
                else if (type == "event")
                {
                    HostEvent?.Invoke(
                        root.TryGetProperty("kind", out var kind) ? kind.GetUInt32() : 0,
                        root.TryGetProperty("text", out var text) ? text.GetString() ?? "" : "");
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (IOException) { }
        finally
        {
            foreach (var item in pending) item.Value.TrySetException(new IOException("Fluent.RRA Air Helper 管道已断开"));
            pending.Clear();
        }
    }

    public async Task<JsonElement> SendAsync(string command, object payload, int timeoutMs = 60000)
    {
        if (writer is null || pipe?.IsConnected != true)
            throw new InvalidOperationException("Fluent.RRA Air Helper 尚未连接");
        var id = Interlocked.Increment(ref nextId);
        var completion = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!pending.TryAdd(id, completion)) throw new InvalidOperationException("请求 ID 冲突");
        try
        {
            var line = JsonSerializer.Serialize(new { id, command, payload });
            await writeGate.WaitAsync(lifetime.Token);
            try
            {
                await writer.WriteLineAsync(line.AsMemory(), lifetime.Token);
                await writer.FlushAsync(lifetime.Token);
            }
            finally { writeGate.Release(); }
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
            timeout.CancelAfter(timeoutMs);
            return await completion.Task.WaitAsync(timeout.Token);
        }
        finally
        {
            pending.TryRemove(id, out _);
        }
    }

    public async Task ShutdownAsync()
    {
        try
        {
            if (IsConnected)
                await SendAsync("shutdown", new { }, 5000).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or InvalidOperationException) { }
        if (helper is not null)
        {
            try
            {
                if (!helper.HasExited)
                    await helper.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is TimeoutException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
        }
        await DisposeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0) return;
        if (!lifetime.IsCancellationRequested) lifetime.Cancel();
        writer?.Dispose();
        reader?.Dispose();
        pipe?.Dispose();
        if (readLoop is not null)
        {
            try { await readLoop.ConfigureAwait(false); } catch { }
        }
        helper?.Dispose();
        writer = null;
        reader = null;
        pipe = null;
        readLoop = null;
        helper = null;
        writeGate.Dispose();
        lifetime.Dispose();
    }
}
