using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Fluent.RRA.Air;

/// <summary>Installs versioned game-channel payloads described by the public profile manifest.</summary>
internal static class GameProfileInstaller
{
    private const string ProfileId = "genshin-impact-pc";
    private static string RemoteManifest => Environment.GetEnvironmentVariable("RRA_AIR_GAME_PROFILE_URL") ?? "https://raw.githubusercontent.com/CrySand/Fluent.RRA.Air/main/game-profiles/genshin/manifest.json";
    private static readonly HttpClient ControlClient = CreateClient(TimeSpan.FromSeconds(8));
    private static readonly HttpClient DownloadClient = CreateClient(TimeSpan.FromMinutes(20));

    private static HttpClient CreateClient(TimeSpan timeout)
    {
        var client = new HttpClient { Timeout = timeout };
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        client.DefaultRequestHeaders.TryAddWithoutValidation("Referer", "https://open.biligame.com/");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json, application/zip, */*");
        return client;
    }

    internal sealed class Change
    {
        internal List<(string Original, string Backup)> Backups { get; } = [];
        internal List<string> Installed { get; } = [];
    }

    internal sealed record ProfileStatus(string Revision, string Version, string State, long ArchiveBytes, bool Ready,
        bool GlobalConversionAvailable, string GlobalConversionReason);

    internal static async Task<ProfileStatus> GetStatusAsync()
    {
        JsonElement manifest = await LoadManifestAsync();
        JsonElement sdk = manifest.GetProperty("regions").GetProperty("bilibili").GetProperty("sdk");
        string cacheId = SafeName(sdk.GetProperty("cacheId").GetString());
        long bytes = sdk.GetProperty("archiveBytes").GetInt64();
        string version = sdk.GetProperty("version").GetString() ?? "";
        bool ready = await CacheMatchesAsync(Path.Combine(CacheRoot, "sdk", cacheId),
            sdk.GetProperty("treeSha256").GetString()!.ToLowerInvariant(),
            sdk.GetProperty("plugin").GetString()!, sdk.GetProperty("pluginSha256").GetString()!.ToLowerInvariant(),
            sdk.GetProperty("pluginBytes").GetInt64());
        JsonElement global = manifest.GetProperty("regions").GetProperty("global");
        bool globalAvailable = global.TryGetProperty("conversion", out JsonElement conversion) &&
            conversion.TryGetProperty("mode", out JsonElement mode) && mode.GetString() == "client-diff" &&
            conversion.TryGetProperty("available", out JsonElement available) && available.GetBoolean() &&
            conversion.TryGetProperty("planner", out JsonElement planner) && planner.GetString() == "official-sophon-main-v1";
        string globalReason = globalAvailable ? "国际服客户端差异包可用"
            : global.TryGetProperty("conversion", out conversion) && conversion.TryGetProperty("reason", out JsonElement reason)
                ? reason.GetString() ?? "国际服转换资料未就绪" : "国际服客户端差异资料尚未发布";
        return new ProfileStatus(manifest.GetProperty("revision").GetString() ?? "", version,
            ready ? "B 服完整 SDK 已缓存并通过 SHA-256 校验" : "B 服完整 SDK 尚未缓存", bytes, ready,
            globalAvailable, globalReason);
    }

    internal static async Task DownloadBilibiliSdkAsync()
    {
        JsonElement manifest = await LoadManifestAsync();
        await EnsureSdkAsync(manifest.GetProperty("regions").GetProperty("bilibili").GetProperty("sdk"));
    }

    private static string CacheRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Fluent.RRA.Air", "game-profiles");

    internal static async Task<Change> PrepareAsync(int target, string gameDirectory)
    {
        if (target != 1 && target != 2) return new Change();
        JsonElement manifest = await LoadManifestAsync();
        string regionName = target == 1 ? "official" : "bilibili";
        JsonElement region = manifest.GetProperty("regions").GetProperty(regionName);
        string plugins = Path.Combine(gameDirectory, "YuanShen_Data", "Plugins");
        string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff");
        var change = new Change();
        try
        {
            if (target == 1)
            {
                // Both the plugin entry point and its complete runtime tree must stop loading.
                foreach (string name in new[] { "PCGameSDK.dll", "BLPlatform64" })
                {
                    string original = Path.Combine(plugins, name);
                    if (!File.Exists(original) && !Directory.Exists(original)) continue;
                    string backup = original + ".rra-disabled-" + stamp;
                    MoveEntry(original, backup);
                    change.Backups.Add((original, backup));
                }
                return change;
            }

            string cache = await EnsureSdkAsync(region.GetProperty("sdk"));
            Directory.CreateDirectory(plugins);
            foreach (string source in Directory.EnumerateFileSystemEntries(cache))
            {
                string destination = Path.Combine(plugins, Path.GetFileName(source));
                if (File.Exists(destination) || Directory.Exists(destination))
                {
                    string backup = destination + ".rra-backup-" + stamp;
                    MoveEntry(destination, backup);
                    change.Backups.Add((destination, backup));
                }
                CopyEntry(source, destination);
                change.Installed.Add(destination);
            }
            return change;
        }
        catch
        {
            Rollback(change);
            throw;
        }
    }

    internal static void Rollback(Change? change)
    {
        if (change is null) return;
        foreach (string installed in change.Installed)
        {
            if (Directory.Exists(installed)) Directory.Delete(installed, true);
            else if (File.Exists(installed)) File.Delete(installed);
        }
        foreach ((string original, string backup) in change.Backups)
        {
            if (!File.Exists(backup) && !Directory.Exists(backup)) continue;
            if (Directory.Exists(original)) Directory.Delete(original, true);
            else if (File.Exists(original)) File.Delete(original);
            MoveEntry(backup, original);
        }
    }

    internal static void Commit(Change? change)
    {
        if (change is null) return;
        // Confirmed channel switches no longer need the old side of the
        // transaction. Both the official SDK cache and a fresh install can
        // reproduce it, so do not leave 186 MiB duplicates in game\Plugins.
        foreach ((_, string backup) in change.Backups)
        {
            if (Directory.Exists(backup)) Directory.Delete(backup, true);
            else if (File.Exists(backup)) File.Delete(backup);
        }
        change.Backups.Clear();
    }

    private static async Task<JsonElement> LoadManifestAsync()
    {
        string cached = Path.Combine(CacheRoot, "manifest.json");
        try
        {
            string text = await ControlClient.GetStringAsync(RemoteManifest + "?t=" + DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            using JsonDocument remote = JsonDocument.Parse(text);
            if (ValidManifest(remote.RootElement))
            {
                Directory.CreateDirectory(CacheRoot);
                await File.WriteAllTextAsync(cached, text, new UTF8Encoding(false));
                return remote.RootElement.Clone();
            }
        }
        catch
        {
            // Offline conversion uses the last verified remote copy, then the bundled baseline.
        }
        foreach (string path in new[] { cached, Path.Combine(AppContext.BaseDirectory, "game-profiles", "genshin", "manifest.json") })
        {
            try
            {
                if (!File.Exists(path)) continue;
                using JsonDocument local = JsonDocument.Parse(await File.ReadAllTextAsync(path));
                if (ValidManifest(local.RootElement)) return local.RootElement.Clone();
            }
            catch { }
        }
        throw new InvalidDataException("没有可用的游戏区服资料清单（云端、缓存与随包基线均不可用）。");
    }

    private static bool ValidManifest(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object &&
        root.TryGetProperty("schemaVersion", out JsonElement version) && version.TryGetInt32(out int schema) && schema is 1 or 2 or 3 &&
        root.TryGetProperty("id", out JsonElement id) && id.GetString() == ProfileId &&
        root.TryGetProperty("regions", out JsonElement regions) &&
        regions.TryGetProperty("official", out _) && regions.TryGetProperty("bilibili", out _) && regions.TryGetProperty("global", out _);

    private static async Task<string> EnsureSdkAsync(JsonElement sdk)
    {
        string cacheId = SafeName(sdk.GetProperty("cacheId").GetString());
        string expectedTree = sdk.GetProperty("treeSha256").GetString()!.ToLowerInvariant();
        string expectedArchive = sdk.GetProperty("archiveSha256").GetString()!.ToLowerInvariant();
        long expectedArchiveBytes = sdk.GetProperty("archiveBytes").GetInt64();
        string expectedPlugin = sdk.GetProperty("pluginSha256").GetString()!.ToLowerInvariant();
        long expectedPluginBytes = sdk.GetProperty("pluginBytes").GetInt64();
        string pluginName = sdk.GetProperty("plugin").GetString()!;
        string cache = Path.Combine(CacheRoot, "sdk", cacheId);
        if (await CacheMatchesAsync(cache, expectedTree, pluginName, expectedPlugin, expectedPluginBytes)) return cache;

        string archives = Path.Combine(CacheRoot, "archives");
        Directory.CreateDirectory(archives);
        string archive = Path.Combine(archives, cacheId + ".zip");
        bool archiveOk = File.Exists(archive) && new FileInfo(archive).Length == expectedArchiveBytes &&
            await FileMatchesAsync(archive, expectedArchive);
        if (!archiveOk)
        {
            string part = archive + ".part-" + Guid.NewGuid().ToString("N");
            try
            {
                using HttpResponseMessage response = await DownloadClient.GetAsync(sdk.GetProperty("url").GetString(), HttpCompletionOption.ResponseHeadersRead);
                if (!response.IsSuccessStatusCode)
                    throw new InvalidOperationException($"官方 B 服 SDK 下载失败：HTTP {(int)response.StatusCode} {response.ReasonPhrase}。请检查网络/地区策略后重试；未修改游戏文件。");
                await using (Stream input = await response.Content.ReadAsStreamAsync())
                await using (FileStream output = new(part, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072, true))
                    await input.CopyToAsync(output);
                if (new FileInfo(part).Length != expectedArchiveBytes || !await FileMatchesAsync(part, expectedArchive))
                    throw new InvalidDataException("官方 B 服 SDK 下载包长度或 SHA-256 不匹配，已拒绝解压。");
                File.Move(part, archive, true);
            }
            finally
            {
                if (File.Exists(part)) File.Delete(part);
            }
        }

        string staging = cache + ".staging-" + Guid.NewGuid().ToString("N");
        try
        {
            Directory.CreateDirectory(staging);
            using (ZipArchive zip = ZipFile.OpenRead(archive))
            {
                ZipArchiveEntry? marker = zip.Entries.FirstOrDefault(e => e.Name == pluginName && e.Length == expectedPluginBytes);
                if (marker is null) throw new InvalidDataException("官方 SDK 包中未找到预期的 64 位插件入口。");
                string prefix = marker.FullName[..(marker.FullName.LastIndexOf('/') + 1)];
                string stagingRoot = Path.GetFullPath(staging) + Path.DirectorySeparatorChar;
                foreach (ZipArchiveEntry entry in zip.Entries.Where(e => e.FullName.StartsWith(prefix, StringComparison.Ordinal)))
                {
                    string relative = entry.FullName[prefix.Length..];
                    if (relative.Length == 0) continue;
                    string destination = Path.GetFullPath(Path.Combine(staging, relative.Replace('/', Path.DirectorySeparatorChar)));
                    if (!destination.StartsWith(stagingRoot, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("SDK 压缩包包含越界路径。");
                    if (entry.FullName.EndsWith('/')) { Directory.CreateDirectory(destination); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    entry.ExtractToFile(destination, true);
                }
            }
            if (!await CacheMatchesAsync(staging, expectedTree, pluginName, expectedPlugin, expectedPluginBytes))
                throw new InvalidDataException("解压后的 B 服 SDK 树 SHA-256 或插件校验失败，已拒绝安装。");
            if (Directory.Exists(cache)) Directory.Delete(cache, true);
            Directory.Move(staging, cache);
            return cache;
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }
    }

    private static async Task<bool> CacheMatchesAsync(string root, string expectedTree, string plugin, string expectedPlugin, long expectedPluginBytes)
    {
        if (!Directory.Exists(root)) return false;
        string pluginPath = Path.Combine(root, plugin);
        if (!File.Exists(pluginPath) || new FileInfo(pluginPath).Length != expectedPluginBytes) return false;
        if (!await FileMatchesAsync(pluginPath, expectedPlugin)) return false;
        string actual = await ComputeTreeHashAsync(root);
        return actual.Equals(expectedTree, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<string> ComputeTreeHashAsync(string root)
    {
        using IncrementalHash tree = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
                     .OrderBy(p => Path.GetRelativePath(root, p).Replace('\\', '/'), StringComparer.Ordinal))
        {
            string relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            await using FileStream stream = File.OpenRead(file);
            byte[] digest = await SHA256.HashDataAsync(stream);
            byte[] line = Encoding.UTF8.GetBytes(relative + "\0" + stream.Length + "\0" + Convert.ToHexStringLower(digest) + "\n");
            tree.AppendData(line);
        }
        return Convert.ToHexStringLower(tree.GetHashAndReset());
    }

    private static async Task<bool> FileMatchesAsync(string path, string expectedSha256)
    {
        await using FileStream stream = File.OpenRead(path);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(stream)).Equals(expectedSha256, StringComparison.OrdinalIgnoreCase);
    }

    private static string SafeName(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')
            ? value : throw new InvalidDataException("游戏资料缓存标识无效。");

    private static void MoveEntry(string source, string destination)
    {
        if (Directory.Exists(source)) Directory.Move(source, destination);
        else File.Move(source, destination);
    }

    private static void CopyEntry(string source, string destination)
    {
        if (File.Exists(source)) { File.Copy(source, destination, true); return; }
        Directory.CreateDirectory(destination);
        foreach (string child in Directory.EnumerateFileSystemEntries(source))
            CopyEntry(child, Path.Combine(destination, Path.GetFileName(child)));
    }
}
