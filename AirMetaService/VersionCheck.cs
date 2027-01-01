using System.Text.Json;

namespace Fluent.RRA.Air.Meta;

/// <summary>Read-only version report: installed version, latest official tags and installability of conversion builds.</summary>
internal static class VersionCheck
{
    public static async Task<int> RunAsync(string[] args, bool json)
    {
        string game = Path.GetFullPath(Arg(args, "--game") ?? throw new ArgumentException("--game is required"));
        string installed = InstalledClient.ReadInstalledVersion(game);
        string region = InstalledClient.DetectRegion(game);
        using var client = new OfficialMetadataClient();
        var warnings = new List<string>();

        async Task<string?> LatestAsync(string regionKey)
        {
            try
            {
                var (_, main) = await client.GetBranchesAsync(regionKey).ConfigureAwait(false);
                return main.Tag;
            }
            catch (Exception ex) when (ex is HttpRequestException or TimeoutException or InvalidOperationException or TaskCanceledException)
            {
                lock (warnings) warnings.Add($"{regionKey}: {ex.Message}");
                return null;
            }
        }

        async Task<bool> PublishedAsync(string regionKey)
        {
            try
            {
                var build = await client.GetBuildForTagAsync(regionKey, installed).ConfigureAwait(false);
                return build.Tag.Equals(installed, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is HttpRequestException or TimeoutException or InvalidOperationException or InvalidDataException or TaskCanceledException)
            {
                return false;
            }
        }

        var latestCnTask = LatestAsync("cn");
        var latestOsTask = LatestAsync("os");
        await Task.WhenAll(latestCnTask, latestOsTask).ConfigureAwait(false);
        string? latestCn = latestCnTask.Result;
        string? latestOs = latestOsTask.Result;
        if (latestCn is null && latestOs is null)
            throw new InvalidOperationException("无法连接官方版本接口，请检查网络后重试。");

        var publishedCnTask = PublishedAsync("cn");
        var publishedOsTask = PublishedAsync("os");
        await Task.WhenAll(publishedCnTask, publishedOsTask).ConfigureAwait(false);
        bool publishedCn = publishedCnTask.Result;
        bool publishedOs = publishedOsTask.Result;

        Version? installedVersion = Version.TryParse(installed, out var iv) ? iv : null;
        var latestVersions = new[] { latestCn, latestOs }
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => Version.TryParse(v!, out var parsed) ? parsed : null)
            .Where(v => v is not null)
            .Cast<Version>()
            .ToArray();
        Version? latest = latestVersions.Length == 0 ? null : latestVersions.Max();
        bool isLatest = installedVersion is not null && latest is not null && installedVersion == latest;
        bool hasUpdate = installedVersion is not null && latest is not null && latest > installedVersion;
        string? warning = warnings.Count == 0 ? null : string.Join("; ", warnings);

        if (json)
        {
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                installedVersion = installed,
                clientRegion = region,
                latestCn,
                latestOs,
                isLatest,
                hasUpdate,
                publishedCn,
                publishedOs,
                canConvertBetweenRegions = publishedCn && publishedOs,
                warning,
            }));
        }
        else
        {
            Console.WriteLine($"本地版本：{installed}（{region}）");
            Console.WriteLine($"官方最新：CN={latestCn ?? "未知"} / Global={latestOs ?? "未知"}");
            Console.WriteLine(isLatest ? "当前已是最新版本。" : hasUpdate ? "官方已有新版本。" : "官方未提供当前版本的构建资料。");
            Console.WriteLine($"转换资料：CN={publishedCn}, Global={publishedOs}");
            if (warning is not null) Console.WriteLine("提示：" + warning);
        }
        return 0;
    }

    private static string? Arg(string[] args, string name)
    {
        int i = Array.FindIndex(args, a => a.Equals(name, StringComparison.OrdinalIgnoreCase));
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }
}
