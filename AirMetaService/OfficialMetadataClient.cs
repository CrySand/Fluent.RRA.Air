namespace Fluent.RRA.Air.Meta;

internal sealed record RegionProfile(
    string Key, string DisplayName, string ConnectBase, string DownloaderBase,
    string LauncherId, string GameId, string[] ManifestHostSuffixes);

/// <summary>
/// Strictly read-only official metadata client (GET only, fixed hosts, no proxy or credentials).
/// Manifest passwords stay in memory for the getBuild query and are never serialized to output.
/// </summary>
internal sealed class OfficialMetadataClient : IDisposable
{
    private static readonly RegionProfile[] Profiles =
    [
        new("cn", "国服 / 官服", "https://hyp-api.mihoyo.com", "https://downloader-api.mihoyo.com", "jGHBHlcOq1", "1Z8W5NHUQb", [".yuanshen.com", ".mihoyo.com"]),
        new("os", "国际服（接口结构派生，未实测）", "https://sg-hyp-api.hoyoverse.com", "https://sg-downloader-api.hoyoverse.com", "VYTpXlbWo8", "gopR6Cufr3", [".hoyoverse.com"]),
        new("bili", "B服（接口结构派生，未实测）", "https://hyp-api.mihoyo.com", "https://downloader-api.mihoyo.com", "umfgRO5gh5", "T2S0Gz4Dr2", [".yuanshen.com", ".mihoyo.com"]),
    ];

    // Honor the Windows/system proxy so VPN clients operating in system-proxy
    // mode can reach global HoYoPlay/CDN hosts that are otherwise unreachable.
    private readonly HttpClient http = new(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = true, UseCookies = false })
    {
        Timeout = TimeSpan.FromSeconds(35),
    };

    public OfficialMetadataClient()
    {
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Fluent.RRA.Air/0.2.3 client-profile-converter");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    }

    public static RegionProfile GetProfile(string region) =>
        Profiles.SingleOrDefault(p => p.Key.Equals(region, StringComparison.OrdinalIgnoreCase))
        ?? throw new ArgumentException("region must be cn, os, or bili");

    public void Dispose() => http.Dispose();

    public async Task<(GameBranch Branch, BranchCredentials Main)> GetBranchesAsync(string region, CancellationToken token = default)
    {
        var profile = GetProfile(region);
        string uri = $"{profile.ConnectBase}/hyp/hyp-connect/api/getGameBranches?game_ids[]={profile.GameId}&launcher_id={profile.LauncherId}";
        var envelope = await GetJsonAsync<ApiEnvelope<BranchData>>(uri, token).ConfigureAwait(false);
        if (envelope.Retcode != 0 || envelope.Data is null)
            throw new InvalidOperationException($"官方分支接口返回 retcode={envelope.Retcode} message={envelope.Message}");
        var branch = envelope.Data.GameBranches.SingleOrDefault(b => b.Game?.Id == profile.GameId)
            ?? throw new InvalidOperationException("官方分支响应未包含预期 game id");
        if (branch.Main is null || string.IsNullOrWhiteSpace(branch.Main.Branch) ||
            string.IsNullOrWhiteSpace(branch.Main.PackageId) || string.IsNullOrWhiteSpace(branch.Main.Password))
            throw new InvalidOperationException("官方分支响应缺少必要 main 字段");
        return (branch, branch.Main);
    }

    public async Task<RemoteBuildSummary> GetBuildAsync(string region, string mainOrPreDownload, CancellationToken token = default)
    {
        var (_, build) = await GetBuildWithDescriptorsAsync(region, mainOrPreDownload, token).ConfigureAwait(false);
        return SummarizeBuild(region, mainOrPreDownload, build);
    }

    internal async Task<(BranchCredentials Main, SophonBuild Build)> GetBuildWithDescriptorsAsync(string region, string mainOrPreDownload, CancellationToken token = default, string? tagOverride = null)
    {
        var profile = GetProfile(region);
        var (game, main) = await GetBranchesAsync(region, token).ConfigureAwait(false);
        var kind = mainOrPreDownload.ToLowerInvariant();
        var branch = kind switch
        {
            "main" => main,
            "pre_download" => game.PreDownload ?? throw new InvalidOperationException("当前官方分支响应没有 pre_download"),
            _ => throw new ArgumentException("branch must be main or pre_download"),
        };
        string requestedTag = string.IsNullOrWhiteSpace(tagOverride) ? branch.Tag : tagOverride.Trim();
        string uri = $"{profile.DownloaderBase}/downloader/sophon_chunk/api/getBuild" +
            $"?branch={Uri.EscapeDataString(branch.Branch)}&package_id={Uri.EscapeDataString(branch.PackageId)}" +
            $"&password={Uri.EscapeDataString(branch.Password)}&tag={Uri.EscapeDataString(requestedTag)}";
        var envelope = await GetJsonAsync<ApiEnvelope<SophonBuild>>(uri, token).ConfigureAwait(false);
        if (envelope.Retcode != 0 || envelope.Data is null || string.IsNullOrWhiteSpace(envelope.Data.Tag))
            throw new InvalidOperationException(
                $"官方未提供版本 {requestedTag} 的构建资料（region={region}, retcode={envelope.Retcode}, message={envelope.Message}）；未修改游戏文件。");
        if (!envelope.Data.Tag.Equals(requestedTag, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(
                $"官方返回的版本 {envelope.Data.Tag} 与请求版本 {requestedTag} 不一致（region={region}）；未修改游戏文件。");
        return (main, envelope.Data);
    }

    /// <summary>
    /// Resolve the official build for the exact version already installed on disk.
    /// The current main-branch tag is deliberately not required, so older or
    /// offline-updated clients can still generate a version-matched diff plan
    /// whenever both CN and Global official endpoints still publish that tag.
    /// </summary>
    public async Task<SophonBuild> GetBuildForTagAsync(string region, string tag, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(tag)) throw new ArgumentException("版本标签不能为空", nameof(tag));
        var (_, build) = await GetBuildWithDescriptorsAsync(region, "main", token, tag.Trim()).ConfigureAwait(false);
        return build;
    }

    internal static RemoteBuildSummary SummarizeBuild(string region, string kind, SophonBuild build)
    {
        return new RemoteBuildSummary(
            region, kind, build.BuildId, build.Tag,
            build.Manifests.Any(m => m.ManifestDownload is not null),
            build.Manifests.Any(m => m.ChunkDownload is not null),
            build.Manifests.Select(m => new CategorySummary(
                m.CategoryId, m.CategoryName, m.MatchingField, m.Manifest?.Id ?? "", m.Manifest?.Checksum ?? "",
                m.Manifest?.CompressedSize ?? 0, m.Manifest?.UncompressedSize ?? 0, m.Stats, m.DeduplicatedStats)).ToArray());
    }

    internal async Task<(BranchCredentials Branch, SophonPatchBuild Build)> GetPatchBuildWithDescriptorsAsync(
        string region, string mainOrPreDownload, CancellationToken token = default)
    {
        var profile = GetProfile(region);
        var (game, main) = await GetBranchesAsync(region, token).ConfigureAwait(false);
        var branch = mainOrPreDownload.ToLowerInvariant() switch
        {
            "main" => main,
            "pre_download" => game.PreDownload ?? throw new InvalidOperationException("当前官方分支响应没有 pre_download"),
            _ => throw new ArgumentException("branch must be main or pre_download"),
        };
        string uri = $"{profile.DownloaderBase}/downloader/sophon_chunk/api/getPatchBuild";
        string body = System.Text.Json.JsonSerializer.Serialize(branch);
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        var envelope = await PostJsonAsync<ApiEnvelope<SophonPatchBuild>>(uri, content, token).ConfigureAwait(false);
        if (envelope.Retcode != 0 || envelope.Data is null)
            throw new InvalidOperationException($"Sophon getPatchBuild 返回 retcode={envelope.Retcode} message={envelope.Message}");
        return (branch, envelope.Data);
    }

    public async Task<byte[]> DownloadBoundedAsync(string region, string absoluteUri, long maxBytes, CancellationToken token = default)
    {
        if (maxBytes <= 0 || maxBytes > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(maxBytes));
        if (!Uri.TryCreate(absoluteUri, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps || string.IsNullOrEmpty(uri.Host))
            throw new InvalidOperationException("Manifest URL 不是合法的 HTTPS 绝对地址");
        var profile = GetProfile(region);
        if (!profile.ManifestHostSuffixes.Any(s => uri.Host.Equals(s.TrimStart('.'), StringComparison.OrdinalIgnoreCase) ||
                                                   uri.Host.EndsWith(s, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Manifest 主机 {uri.Host} 不在固定官方 CDN 允许清单内");
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        HttpResponseMessage response;
        try { response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false); }
        catch (HttpRequestException) { throw new HttpRequestException("Manifest 下载失败（网络不可用或 TLS 失败；URL 已隐藏）"); }
        catch (TaskCanceledException) when (!token.IsCancellationRequested) { throw new TimeoutException("Manifest 下载超时（URL 已隐藏）"); }
        using (response)
        {
            if (!response.IsSuccessStatusCode) throw new HttpRequestException($"Manifest 下载 HTTP {(int)response.StatusCode}");
            if (response.Content.Headers.ContentLength is long declared && declared > maxBytes)
                throw new InvalidDataException($"Manifest 响应声明 {declared} 字节，超过上限 {maxBytes}");
            await using var input = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            using var output = new MemoryStream();
            byte[] buffer = new byte[131072];
            long total = 0;
            while (true)
            {
                int read = await input.ReadAsync(buffer, token).ConfigureAwait(false);
                if (read == 0) break;
                total += read;
                if (total > maxBytes) throw new InvalidDataException($"Manifest 下载超过上限 {maxBytes} 字节，已终止");
                output.Write(buffer, 0, read);
            }
            return output.ToArray();
        }
    }

    private async Task<T> GetJsonAsync<T>(string uri, CancellationToken token)
    {
        // Exception messages deliberately omit RequestUri: the getBuild query contains a
        // short-lived manifest access password which must not leak into logs.
        HttpResponseMessage response;
        try
        {
            response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        }
        catch (HttpRequestException) { throw new HttpRequestException("官方元数据请求失败（网络不可用或 TLS 失败；URL 已隐藏）"); }
        catch (TaskCanceledException) when (!token.IsCancellationRequested) { throw new TimeoutException("官方元数据请求超时（URL 已隐藏）"); }
        using (response)
        {
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"官方元数据接口 HTTP {(int)response.StatusCode}");
            await using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            return await System.Text.Json.JsonSerializer.DeserializeAsync<T>(stream, cancellationToken: token).ConfigureAwait(false)
                ?? throw new InvalidOperationException("官方元数据响应为空或 JSON 无效");
        }
    }

    private async Task<T> PostJsonAsync<T>(string uri, HttpContent content, CancellationToken token)
    {
        // The branch JSON contains an access password in its body; never include request details in errors.
        HttpResponseMessage response;
        try { response = await http.PostAsync(uri, content, token).ConfigureAwait(false); }
        catch (HttpRequestException) { throw new HttpRequestException("官方补丁元数据请求失败（网络不可用或 TLS 失败；请求内容已隐藏）"); }
        catch (TaskCanceledException) when (!token.IsCancellationRequested) { throw new TimeoutException("官方补丁元数据请求超时（请求内容已隐藏）"); }
        using (response)
        {
            if (!response.IsSuccessStatusCode) throw new HttpRequestException($"官方补丁元数据接口 HTTP {(int)response.StatusCode}");
            await using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            return await System.Text.Json.JsonSerializer.DeserializeAsync<T>(stream, cancellationToken: token).ConfigureAwait(false)
                ?? throw new InvalidOperationException("官方补丁元数据响应为空或 JSON 无效");
        }
    }
}
