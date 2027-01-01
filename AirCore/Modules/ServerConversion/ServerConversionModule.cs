using System.Text.Json;
using Fluent.RRA.Air.Core.Abstractions;
using Fluent.RRA.Air.Core.Models;

namespace Fluent.RRA.Air.Core.Modules.ServerConversion;

/// <summary>
/// Server conversion pipeline: layout detection → official client diff (when needed)
/// → transactional channel payload → helper config write. UI only reports progress.
/// </summary>
public sealed class ServerConversionModule
{
    private readonly IHostClientFactory hostFactory;
    private readonly IClientConverter converter;
    private readonly IChannelProfileService profileService;
    private readonly GameInstallation.GameInstallationModule installation;
    private readonly IAirLog log;

    public ServerConversionModule(
        IHostClientFactory hostFactory,
        IClientConverter converter,
        IChannelProfileService profileService,
        GameInstallation.GameInstallationModule installation,
        IAirLog log)
    {
        this.hostFactory = hostFactory;
        this.converter = converter;
        this.profileService = profileService;
        this.installation = installation;
        this.log = log;
    }

    public Task<ChannelProfileStatus> GetProfileStatusAsync(CancellationToken cancellationToken = default) =>
        profileService.GetStatusAsync(cancellationToken);

    public Task DownloadBilibiliSdkAsync() => profileService.DownloadBilibiliSdkAsync();

    public async Task<ServerConversionResult> ConvertAsync(
        ServerConversionRequest request,
        IProgress<ServerConversionProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.TargetServer == ServerKind.Auto)
            {
                const string message = "自动模式：后续启动将保持 config.ini 渠道不变。";
                log.Append("[服务器] 已切换为自动模式：后续启动保持 config.ini 渠道不变。");
                return new ServerConversionResult(
                    ServerConversionOutcome.Success,
                    ServerKind.Auto,
                    "auto",
                    request.GameExecutablePath,
                    message);
            }

            var info = installation.Inspect(request.GameExecutablePath);
            if (info is null)
                return Fail(request, "转换失败：请先选择有效的游戏路径。", progress,
                    "[服务器] 转换失败：请先选择有效的游戏路径。");

            if (request.TargetServer == ServerKind.Global)
            {
                var status = await profileService.GetStatusAsync(cancellationToken).ConfigureAwait(false);
                if (!status.GlobalConversionAvailable)
                {
                    string reason = status.GlobalConversionReason;
                    return Fail(request, "未执行：" + reason, progress, "[服务器] 未执行：" + reason);
                }
            }

            string directory = info.Directory;
            string? direction = null;
            if (request.TargetServer == ServerKind.Global)
            {
                if (info.HasCnLayout) direction = "cn-to-os";
                else if (!info.HasGlobalLayout)
                    return Fail(request, "转换失败：未找到可用的国服或国际服客户端目录。", progress,
                        "[服务器] 转换失败：未找到可用的国服或国际服客户端目录。");
            }
            else
            {
                if (info.HasGlobalLayout) direction = "os-to-cn";
                else if (!info.HasCnLayout)
                    return Fail(request, "转换失败：未找到可用的国服或国际服客户端目录。", progress,
                        "[服务器] 转换失败：未找到可用的国服或国际服客户端目录。");
            }

            if (direction is not null)
            {
                bool toGlobal = direction == "cn-to-os";
                log.Append(toGlobal
                    ? "[服务器] 开始官方 Sophon CN→Global 客户端差异转换：按本地与官方同版本动态生成差异计划。"
                    : "[服务器] 检测到国际服客户端，先执行官方 Sophon Global→CN 反向差异转换。");
                progress?.Report(new ServerConversionProgress(
                    ServerConversionStage.ConvertingClient,
                    3,
                    "正在校验官方区服清单与差异计划…",
                    (toGlobal ? "CN → Global" : "Global → CN") + " · 官方 Sophon 动态版本差异块"));

                string sourceExecutable = Path.Combine(directory, toGlobal ? "YuanShen.exe" : "GenshinImpact.exe");
                int verified = 0;
                void OnConverterLine(string line)
                {
                    line = line.Trim();
                    if (line.StartsWith("Official client manifests:", StringComparison.Ordinal))
                    {
                        progress?.Report(new ServerConversionProgress(
                            ServerConversionStage.ConvertingClient, 8,
                            "官方清单校验通过，正在下载并校验差异块…", line));
                    }
                    else if (line.StartsWith("chunks ", StringComparison.Ordinal) && line.Contains('/'))
                    {
                        string[] parts = line[7..].Split('/');
                        if (parts.Length == 2 && int.TryParse(parts[0], out int n) &&
                            int.TryParse(parts[1], out int total) && total > 0)
                        {
                            progress?.Report(new ServerConversionProgress(
                                ServerConversionStage.ConvertingClient,
                                8 + 72.0 * n / total,
                                $"正在下载、解压并校验官方差异块：{n} / {total}",
                                "每个块校验 XxHash64 与解压 MD5；已校验块会缓存，网络中断可断点复用。"));
                        }
                    }
                    else if (line.StartsWith("verified ", StringComparison.Ordinal))
                    {
                        verified++;
                        progress?.Report(new ServerConversionProgress(
                            ServerConversionStage.ConvertingClient,
                            80 + 19.0 * Math.Min(verified, 58) / 58,
                            $"正在隔离目录重建并校验目标文件：{verified} 个",
                            line[9..]));
                    }
                    else if (line.StartsWith("Dry-run complete:", StringComparison.Ordinal))
                    {
                        progress?.Report(new ServerConversionProgress(
                            ServerConversionStage.ConvertingClient, 96,
                            "全部目标文件校验通过，正在提交转换…", line));
                    }
                    else if (line.StartsWith("Committed ", StringComparison.Ordinal))
                    {
                        progress?.Report(new ServerConversionProgress(
                            ServerConversionStage.ConvertingClient, 100,
                            "转换已提交，正在确认配置与渠道标记…", line));
                    }
                }

                await converter.ConvertClientAsync(sourceExecutable, direction, OnConverterLine, cancellationToken)
                    .ConfigureAwait(false);
                log.Append(toGlobal
                    ? "[服务器] CN→Global 客户端转换完成，继续写入国际服渠道配置。"
                    : $"[服务器] Global→CN 反向转换完成，继续应用到 {ServerCatalog.LabelKey(request.TargetServer)}。");
            }

            string expectedExe = ServerCatalog.ExecutableName(request.TargetServer)
                ?? throw new InvalidOperationException("目标服务器没有对应的游戏入口。");
            string executable = Path.Combine(directory, expectedExe);
            if (!File.Exists(executable))
                throw new FileNotFoundException("未找到目标客户端 " + expectedExe + "。", executable);

            bool sdkCached = false;
            if (request.TargetServer == ServerKind.BilibiliChina)
            {
                try { sdkCached = (await profileService.GetStatusAsync(cancellationToken).ConfigureAwait(false)).Ready; }
                catch { }
            }
            string stageMessage = request.TargetServer switch
            {
                ServerKind.BilibiliChina => sdkCached ? "正在安装并校验官方 B 服 SDK…" : "首次使用：正在下载约 162 MB 官方 B 服 SDK，解压并校验完整性…",
                ServerKind.OfficialChina => "正在停用 B 服运行库并准备官服配置…",
                _ => "正在写入并校验国际服渠道配置…",
            };
            string stageDetail = request.TargetServer switch
            {
                ServerKind.BilibiliChina => "将写入 PCGameSDK.dll + BLPlatform64；请保持网络连接，勿关闭应用。",
                ServerKind.OfficialChina => "目标配置：channel=1 / sub_channel=1 / cps=mihoyo",
                _ => "目标配置：channel=1 / sub_channel=0 / cps=mihoyo",
            };
            progress?.Report(new ServerConversionProgress(
                ServerConversionStage.InstallingChannel, 86, stageMessage, stageDetail));

            IHostClient? client = null;
            ChannelChange? pluginChange = null;
            try
            {
                client = hostFactory.Create();
                client.HostEvent += OnHostEvent;
                await client.StartHelperAsync().ConfigureAwait(false);
                pluginChange = await profileService.PrepareAsync(request.TargetServer, directory, cancellationToken)
                    .ConfigureAwait(false);
                progress?.Report(new ServerConversionProgress(
                    ServerConversionStage.WritingConfig, 94, "正在写入并回读校验渠道配置…"));

                var response = await client.SendAsync("convert-server", new
                {
                    gamePath = executable,
                    serverKind = (int)request.TargetServer,
                }, 15000).ConfigureAwait(false);
                int result = response.GetProperty("result").GetInt32();
                if (result != 0)
                    throw new InvalidOperationException(DescribeHostResult(result));

                profileService.Commit(pluginChange);
                pluginChange = null;
                log.Append($"[服务器] 转换成功并已生效：{ServerCatalog.LabelKey(request.TargetServer)}；config.ini 已校验并更新，当前客户端：{executable}。");
                string done = $"转换已完成：{ServerCatalog.LabelKey(request.TargetServer)}。";
                progress?.Report(new ServerConversionProgress(ServerConversionStage.Completed, 100, done));
                return new ServerConversionResult(
                    ServerConversionOutcome.Success,
                    request.TargetServer,
                    request.TargetBranch,
                    executable,
                    done);
            }
            catch
            {
                profileService.Rollback(pluginChange);
                pluginChange = null;
                throw;
            }
            finally
            {
                if (client is not null)
                {
                    client.HostEvent -= OnHostEvent;
                    try
                    {
                        await client.ShutdownAsync().ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        log.Append("[服务器] 关闭转换 Helper 时忽略：" + ex.Message);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            log.Append("[服务器] 转换已取消。");
            progress?.Report(new ServerConversionProgress(ServerConversionStage.Cancelled, 0, "转换已取消。"));
            return new ServerConversionResult(
                ServerConversionOutcome.Cancelled,
                request.TargetServer,
                request.TargetBranch,
                request.GameExecutablePath,
                "转换已取消。");
        }
        catch (Exception ex)
        {
            log.Append("[服务器] 转换失败：" + ex.Message);
            progress?.Report(new ServerConversionProgress(
                ServerConversionStage.Failed, 0, "转换失败：" + ex.Message, ex.Message));
            return new ServerConversionResult(
                ServerConversionOutcome.Failed,
                request.TargetServer,
                request.TargetBranch,
                request.GameExecutablePath,
                "转换失败：" + ex.Message,
                ex.Message);
        }
    }

    private ServerConversionResult Fail(
        ServerConversionRequest request,
        string message,
        IProgress<ServerConversionProgress>? progress,
        string logLine)
    {
        log.Append(logLine);
        progress?.Report(new ServerConversionProgress(ServerConversionStage.Failed, 0, message));
        return new ServerConversionResult(
            ServerConversionOutcome.Failed,
            request.TargetServer,
            request.TargetBranch,
            request.GameExecutablePath,
            message,
            message.StartsWith("转换失败：", StringComparison.Ordinal) ? message["转换失败：".Length..] : message);
    }

    private void OnHostEvent(uint kind, string text)
    {
        if (kind == 1 && !string.IsNullOrEmpty(text)) log.Append(text);
    }

    private static string DescribeHostResult(int result) => result switch
    {
        2 => "Host 正忙（游戏会话仍在运行）",
        3 => "目标客户端可执行文件不存在",
        4 => "所选渠道与目标客户端可执行文件不匹配",
        5 => "config.ini 读取、备份或写入失败",
        _ => $"Host 返回错误 {result}",
    };
}
