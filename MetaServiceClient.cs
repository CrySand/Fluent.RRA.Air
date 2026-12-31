using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Fluent.RRA.Air;

internal sealed class MetaServiceException : Exception
{
    public MetaServiceException(string message) : base(message) { }
}

/// <summary>Runs the bundled Air client converter for official CN↔Global client-tree conversion.</summary>
internal static class MetaServiceClient
{
    private static string ExecutablePath => Path.Combine(AppContext.BaseDirectory, "MetaService", "Fluent.RRA.Air.MetaService.exe");

    private static string GameDirectory(string gameExe)
    {
        string? directory = Path.GetDirectoryName(gameExe);
        if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException("游戏可执行文件路径无效。", nameof(gameExe));
        return directory;
    }

    public static async Task ConvertClientAsync(string gameExe, string direction, Action<string>? progress, CancellationToken cancellationToken = default)
    {
        // Conversion cache, rebuilt payloads and old-client backups are kept beside this installation.
        string conversionRoot = Path.Combine(AppContext.BaseDirectory,
            "game-profiles", "client-diff", "genshin", direction == "cn-to-os" ? "cn-to-os" : "os-to-cn");
        var args = new List<string>
        {
            "convert-client", "--game", GameDirectory(gameExe), "--direction", direction, "--cache", conversionRoot, "--apply", "--json",
        };
        _ = await RunJsonAsync("客户端转换", TimeSpan.FromMinutes(25), args, progress, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<string> RunJsonAsync(
        string label, TimeSpan timeout, IReadOnlyList<string> commandArgs, Action<string>? progress,
        CancellationToken cancellationToken)
    {
        string helper = ExecutablePath;
        if (!File.Exists(helper))
            throw new MetaServiceException("未找到随包转换组件 MetaService\\Fluent.RRA.Air.MetaService.exe；" + label + "不可用，未修改游戏文件。");
        var startInfo = new ProcessStartInfo
        {
            FileName = helper,
            WorkingDirectory = Path.GetDirectoryName(helper)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (string arg in commandArgs) startInfo.ArgumentList.Add(arg);
        using var process = new Process { StartInfo = startInfo };
        try
        {
            if (!process.Start()) throw new MetaServiceException("无法启动" + label + "组件；未修改游戏文件。");
        }
        catch (Win32Exception ex)
        {
            throw new MetaServiceException($"无法启动{label}组件（{ex.NativeErrorCode}）；未修改游戏文件。");
        }

        Task<string> stdout = PumpAsync(process.StandardOutput, null);
        Task<string> stderr = PumpAsync(process.StandardError, progress);
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        try
        {
            await process.WaitForExitAsync(timeoutSource.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
            try { await process.WaitForExitAsync().ConfigureAwait(false); } catch { }
            if (cancellationToken.IsCancellationRequested) throw;
            throw new MetaServiceException($"{label}超过 {timeout.TotalMinutes:F0} 分钟，已终止转换组件。未完成任何新增写入。");
        }
        string output = await stdout.ConfigureAwait(false);
        string error = await stderr.ConfigureAwait(false);
        if (process.ExitCode != 0)
        {
            string detail = string.IsNullOrWhiteSpace(error) ? output : error;
            detail = detail.Trim();
            if (detail.Length > 800) detail = detail[..800] + "…";
            if (string.IsNullOrWhiteSpace(detail)) detail = $"退出码 {process.ExitCode}";
            throw new MetaServiceException($"{label}失败：{detail}");
        }
        return output;
    }

    private static async Task<string> PumpAsync(StreamReader reader, Action<string>? onLine)
    {
        var collected = new StringBuilder();
        while (await reader.ReadLineAsync().ConfigureAwait(false) is string line)
        {
            collected.AppendLine(line);
            if (!string.IsNullOrWhiteSpace(line)) onLine?.Invoke(line);
        }
        return collected.ToString();
    }
}
