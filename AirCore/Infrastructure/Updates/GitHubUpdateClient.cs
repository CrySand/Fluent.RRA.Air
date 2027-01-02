using System.Net.Http.Headers;
using System.Text.Json;
using Fluent.RRA.Air.Core.Abstractions;
using Fluent.RRA.Air.Core.Models;
using Fluent.RRA.Air.Core.Modules.AppUpdate;

namespace Fluent.RRA.Air.Core.Infrastructure.Updates;

/// <summary>
/// Reads the newest published version from the public GitHub repository.
/// It first asks for the latest release, falls back to the tag list, and finally
/// follows the /releases/latest redirect on github.com. Nothing is downloaded or
/// written locally; callers only receive the tag name and the release page URL.
/// </summary>
public sealed class GitHubUpdateClient : IAppUpdateProvider
{
    private const string OwnerRepo = "CrySand/Fluent.RRA.Air";
    private const string ApiLatestRelease = "https://api.github.com/repos/" + OwnerRepo + "/releases/latest";
    private const string ApiTags = "https://api.github.com/repos/" + OwnerRepo + "/tags?per_page=30";
    private const string ReleaseLatestPage = "https://github.com/" + OwnerRepo + "/releases/latest";
    private static readonly HttpClient SharedClient = new() { Timeout = Timeout.InfiniteTimeSpan };

    private readonly HttpClient client;

    public GitHubUpdateClient(HttpClient? client = null)
    {
        this.client = client ?? SharedClient;
    }

    public async Task<AppUpdateRelease> GetLatestReleaseAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await ReadLatestReleaseAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Fall through to the tag list when the releases endpoint is unavailable.
        }

        try
        {
            return await ReadLatestTagAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Fall through to the public releases/latest redirect as the last option.
        }

        try
        {
            return await ReadReleaseRedirectAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("无法从 Git 仓库读取最新版本信息：" + ex.Message, ex);
        }
    }

    private async Task<AppUpdateRelease> ReadLatestReleaseAsync(CancellationToken cancellationToken)
    {
        string text = await GetStringAsync(ApiLatestRelease, cancellationToken).ConfigureAwait(false);
        using JsonDocument doc = JsonDocument.Parse(text);
        JsonElement root = doc.RootElement;
        string? tag = root.TryGetProperty("tag_name", out JsonElement tagElement) ? tagElement.GetString() : null;
        if (string.IsNullOrWhiteSpace(tag)) throw new InvalidDataException("Git 仓库没有返回版本号。");
        string? html = root.TryGetProperty("html_url", out JsonElement htmlElement) ? htmlElement.GetString() : null;
        string url = string.IsNullOrWhiteSpace(html)
            ? $"https://github.com/{OwnerRepo}/releases/tag/{Uri.EscapeDataString(tag.Trim())}"
            : html!;
        return new AppUpdateRelease(tag.Trim(), url);
    }

    private async Task<AppUpdateRelease> ReadLatestTagAsync(CancellationToken cancellationToken)
    {
        string text = await GetStringAsync(ApiTags, cancellationToken).ConfigureAwait(false);
        using JsonDocument doc = JsonDocument.Parse(text);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) throw new InvalidDataException("Git 标签列表格式无效。");
        string? bestTag = null;
        int[]? bestParts = null;
        foreach (JsonElement item in doc.RootElement.EnumerateArray())
        {
            string? name = item.TryGetProperty("name", out JsonElement nameElement) ? nameElement.GetString() : null;
            if (string.IsNullOrWhiteSpace(name)) continue;
            int[]? parts = AppUpdateModule.ParseVersion(name);
            if (parts is null) continue;
            if (bestParts is null || Compare(parts, bestParts) > 0)
            {
                bestParts = parts;
                bestTag = name.Trim();
            }
        }
        if (bestTag is null) throw new InvalidDataException("Git 仓库中没有可识别的版本标签。");
        return new AppUpdateRelease(bestTag, $"https://github.com/{OwnerRepo}/releases/tag/{Uri.EscapeDataString(bestTag)}");
    }

    private async Task<AppUpdateRelease> ReadReleaseRedirectAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ReleaseLatestPage);
        AddHeaders(request);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(12));
        using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"GitHub 返回了 HTTP {(int)response.StatusCode}。");
        Uri? finalUri = response.RequestMessage?.RequestUri;
        if (finalUri is null) throw new InvalidDataException("Git 仓库没有返回最新版本地址。");
        string path = finalUri.AbsolutePath;
        const string marker = "/releases/tag/";
        int index = path.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (index < 0) throw new InvalidDataException("Git 仓库的最新版本页面中没有版本标签。");
        string tag = Uri.UnescapeDataString(path[(index + marker.Length)..]).Split('?')[0].Trim('/');
        if (string.IsNullOrWhiteSpace(tag)) throw new InvalidDataException("Git 仓库返回了空的版本标签。");
        string releaseUrl = $"https://github.com/{OwnerRepo}/releases/tag/{Uri.EscapeDataString(tag)}";
        return new AppUpdateRelease(tag, releaseUrl);
    }

    private async Task<string> GetStringAsync(string url, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        AddHeaders(request);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(12));
        using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"GitHub 返回了 HTTP {(int)response.StatusCode}。");
        return await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
    }

    private static void AddHeaders(HttpRequestMessage request)
    {
        request.Headers.UserAgent.ParseAdd("Fluent.RRA.Air-UpdateCheck");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    private static int Compare(int[] left, int[] right)
    {
        for (int i = 0; i < 4; i++)
        {
            int diff = left[i].CompareTo(right[i]);
            if (diff != 0) return diff;
        }
        return 0;
    }
}
