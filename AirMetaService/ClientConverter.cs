using System.IO.Hashing;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ZstdSharp;

namespace Fluent.RRA.Air.Meta;

/// <summary>Official Sophon CN→Global client transform. Dry-run downloads and rebuilds in an isolated cache.</summary>
internal static class ClientConverter
{
    private sealed record Op(ManifestAsset? Old, ManifestAsset New, ManifestChunk[] Diff);

    public static async Task<int> RunAsync(string[] args, bool json)
    {
        string game = Path.GetFullPath(Arg(args, "--game") ?? throw new ArgumentException("--game is required"));
        bool apply = args.Contains("--apply", StringComparer.OrdinalIgnoreCase);
        bool planOnly = args.Contains("--plan-only", StringComparer.OrdinalIgnoreCase);
        string direction = (Arg(args, "--direction") ?? "cn-to-os").ToLowerInvariant();
        if (direction is not ("cn-to-os" or "os-to-cn")) throw new ArgumentException("--direction must be cn-to-os or os-to-cn");
        bool toGlobal = direction == "cn-to-os";
        string sourceLayout = toGlobal ? "YuanShen.exe" : "GenshinImpact.exe";
        string sourceData = toGlobal ? "YuanShen_Data" : "GenshinImpact_Data";
        string targetData = toGlobal ? "GenshinImpact_Data" : "YuanShen_Data";
        string cache = Path.GetFullPath(Arg(args, "--cache") ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Fluent.RRA.Air", "game-profiles", "client-diff", "genshin", direction == "cn-to-os" ? "cn-to-os" : "os-to-cn"));
        if (!File.Exists(Path.Combine(game, sourceLayout)) || !Directory.Exists(Path.Combine(game, sourceData)))
            throw new InvalidOperationException($"转换要求当前为 {sourceLayout} + {sourceData}；拒绝在其他布局上执行。");
        if (apply && new[] { "YuanShen", "GenshinImpact" }.Any(n => System.Diagnostics.Process.GetProcessesByName(n).Length > 0))
            throw new InvalidOperationException("游戏仍在运行，不能提交转换。");
        string installedVersion = ReadInstalledVersion(game);
        using var client = new OfficialMetadataClient();
        SophonBuild cnBuild, osBuild;
        try
        {
            // Always resolve the official builds for the installed version instead of
            // the current main tag. Conversion therefore follows the local client
            // across game updates and also works for older still-published tags.
            cnBuild = await client.GetBuildForTagAsync("cn", installedVersion).ConfigureAwait(false);
            osBuild = await client.GetBuildForTagAsync("os", installedVersion).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or TimeoutException)
        {
            throw new InvalidOperationException("无法连接官方 HoYoPlay/Sophon 资源接口。官方国际服 CDN（如 autopatchhk.yuanshen.com）在部分地区需要 VPN/代理；请确认 VPN 已连接并使用 Windows 系统代理模式后重试。未修改整个游戏客户端。原有内部错误：" + ex.Message, ex);
        }
        if (!cnBuild.Tag.Equals(osBuild.Tag, StringComparison.Ordinal) ||
            !installedVersion.Equals(cnBuild.Tag, StringComparison.Ordinal) ||
            !installedVersion.Equals(osBuild.Tag, StringComparison.Ordinal))
            throw new InvalidOperationException($"本地客户端版本 {installedVersion} 与官方 CN/Global 返回版本不一致：cn={cnBuild.Tag}, os={osBuild.Tag}；拒绝混用差异块。");
        SophonBuild sourceBuild = toGlobal ? cnBuild : osBuild, targetBuild = toGlobal ? osBuild : cnBuild;
        using var http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = true, UseCookies = false }) { Timeout = TimeSpan.FromMinutes(5) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Fluent.RRA.Air/0.1.1 client-profile-converter");
        ParsedManifest cnManifest = await ReadManifestAsync(client, http, "cn", cnBuild).ConfigureAwait(false);
        ParsedManifest osManifest = await ReadManifestAsync(client, http, "os", osBuild).ConfigureAwait(false);
        string Key(string n) { int slash = n.IndexOf('/'); return slash >= 0 ? n[(slash + 1)..] : n; }
        var sourceManifest = toGlobal ? cnManifest : osManifest;
        var destinationManifest = toGlobal ? osManifest : cnManifest;
        var cur = sourceManifest.Assets.ToDictionary(a => Key(a.Name), StringComparer.OrdinalIgnoreCase);
        var adds = new List<Op>();
        var replaces = new List<Op>();
        var backups = new List<ManifestAsset>();
        var needed = new Dictionary<string, ManifestChunk>(StringComparer.Ordinal);
        foreach (ManifestAsset target in destinationManifest.Assets)
        {
            if (!cur.TryGetValue(Key(target.Name), out ManifestAsset? old))
            {
                adds.Add(new Op(null, target, target.Chunks)); foreach (var c in target.Chunks) needed[c.Name] = c;
            }
            else if (!old.Md5.Equals(target.Md5, StringComparison.OrdinalIgnoreCase))
            {
                var oldHashes = old.Chunks.Select(c => c.DecompressedMd5).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var diff = target.Chunks.Where(c => !oldHashes.Contains(c.DecompressedMd5)).ToArray();
                replaces.Add(new Op(old, target, diff)); foreach (var c in diff) needed[c.Name] = c;
            }
        }
        foreach (var old in sourceManifest.Assets) if (!destinationManifest.Assets.Any(t => Key(t.Name).Equals(Key(old.Name), StringComparison.OrdinalIgnoreCase))) backups.Add(old);
        if (planOnly)
        {
            double compressedMiB = needed.Values.Sum(c => c.CompressedSize) / 1048576.0;
            Console.Error.WriteLine($"Plan-only complete: local version={installedVersion}; CN={cnManifest.Assets.Length} assets, Global={osManifest.Assets.Length}; direction={direction}; add={adds.Count}, replace={replaces.Count}, backup={backups.Count}, chunks={needed.Count}, compressedMiB={compressedMiB:0.00}");
            if (json) Console.WriteLine(JsonSerializer.Serialize(new { version = installedVersion, cn = cnBuild.BuildId, os = osBuild.BuildId, direction, addCount = adds.Count, replaceCount = replaces.Count, backupCount = backups.Count, chunkCount = needed.Count, compressedMiB, staged = 0, applied = false, planned = true }));
            return 0;
        }
        Directory.CreateDirectory(cache);
        string chunksDir = Path.Combine(cache, "chunks"); Directory.CreateDirectory(chunksDir);
        string targetRoot = Path.Combine(cache, "target"); Directory.CreateDirectory(targetRoot);
        Console.Error.WriteLine($"Official client manifests: version={cnBuild.Tag}; CN={cnManifest.Assets.Length} assets, Global={osManifest.Assets.Length}; direction={direction}; add={adds.Count}, replace={replaces.Count}, backup={backups.Count}, chunks={needed.Count}, compressedMiB={needed.Values.Sum(c => c.CompressedSize) / 1048576.0:0.00}");
        var gate = new SemaphoreSlim(8); int done = 0;
        var downloads = needed.Values.Select(async chunk =>
        {
            await gate.WaitAsync().ConfigureAwait(false);
            try
            {
                string path = Path.Combine(chunksDir, chunk.Name);
                if (!await ChunkValidAsync(path, chunk).ConfigureAwait(false))
                {
                    string url = targetBuild.Manifests.Single(m => m.MatchingField == "game").ChunkDownload!.UrlPrefix.TrimEnd('/') + "/" + chunk.Name + targetBuild.Manifests.Single(m => m.MatchingField == "game").ChunkDownload!.UrlSuffix;
                    byte[] compressed = await GetBytesWithRetryAsync(http, url).ConfigureAwait(false);
                    if (compressed.Length != chunk.CompressedSize) throw new InvalidDataException($"块长度不符 {chunk.Name}");
                    File.WriteAllBytes(path, compressed);
                    if (!await ChunkValidAsync(path, chunk).ConfigureAwait(false)) throw new InvalidDataException($"块 XxHash64/Uzstd 校验失败 {chunk.Name}");
                }
                int n = Interlocked.Increment(ref done); if (n % 1 == 0) Console.Error.WriteLine($"chunks {n}/{needed.Count}");
            }
            finally { gate.Release(); }
        }).ToArray();
        await Task.WhenAll(downloads).ConfigureAwait(false);
        var changed = adds.Concat(replaces).ToArray();
        foreach (var op in changed) await RebuildAsync(game, targetRoot, chunksDir, op).ConfigureAwait(false);
        Console.Error.WriteLine($"Dry-run complete: {changed.Length} target files rebuilt and MD5 verified under {targetRoot}");
        if (!apply)
        {
            if (json) Console.WriteLine(JsonSerializer.Serialize(new { cn = cnBuild.BuildId, os = osBuild.BuildId, addCount = adds.Count, replaceCount = replaces.Count, backupCount = backups.Count, chunkCount = needed.Count, staged = changed.Length, applied = false }));
            return 0;
        }
        string committedBackup = await CommitAsync(game, cache, direction, targetRoot, backups.Concat(replaces.Select(r => r.Old!)).ToArray(), changed.Select(o => o.New).ToArray()).ConfigureAwait(false);
        Console.Error.WriteLine("Committed client transform; backup retained under " + committedBackup);
        if (json) Console.WriteLine(JsonSerializer.Serialize(new { cn = cnBuild.BuildId, os = osBuild.BuildId, direction, addCount = adds.Count, replaceCount = replaces.Count, backupCount = backups.Count, chunkCount = needed.Count, staged = changed.Length, applied = true }));
        return 0;
    }

    private static async Task<ParsedManifest> ReadManifestAsync(OfficialMetadataClient client, HttpClient http, string region, SophonBuild build)
    {
        var m = build.Manifests.Single(x => x.MatchingField == "game");
        string url = m.ManifestDownload!.UrlPrefix.TrimEnd('/') + "/" + m.Manifest!.Id;
        byte[] compressed = await GetBytesWithRetryAsync(http, url).ConfigureAwait(false);
        using var d = new Decompressor();
        byte[] plain = d.Unwrap(compressed, checked((int)m.Manifest.UncompressedSize)).ToArray();
        if (!Convert.ToHexString(MD5.HashData(plain)).Equals(m.Manifest.Checksum, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException($"官方 manifest MD5 校验失败 {region}");
        return SophonManifestParser.Parse(plain);
    }

    private static async Task<bool> ChunkValidAsync(string path, ManifestChunk chunk)
    {
        if (!File.Exists(path) || new FileInfo(path).Length != chunk.CompressedSize) return false;
        byte[] compressed = await File.ReadAllBytesAsync(path).ConfigureAwait(false);
        string hash = Convert.ToHexString(XxHash64.Hash(compressed)).ToLowerInvariant();
        if (!hash.Equals(chunk.Name.Split('_')[0], StringComparison.OrdinalIgnoreCase)) return false;
        using var d = new Decompressor(); byte[] plain = d.Unwrap(compressed).ToArray();
        return Convert.ToHexString(MD5.HashData(plain)).Equals(chunk.DecompressedMd5, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task RebuildAsync(string game, string targetRoot, string chunksDir, Op op)
    {
        string output = Path.Combine(targetRoot, op.New.Name.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(output) && new FileInfo(output).Length == op.New.AssetSize && await Md5FileAsync(output).ConfigureAwait(false) == op.New.Md5.ToLowerInvariant()) return;
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        string oldPath = op.Old is null ? "" : Path.Combine(game, op.Old.Name.Replace('/', Path.DirectorySeparatorChar));
        await using var source = op.Old is not null && File.Exists(oldPath) ? new FileStream(oldPath, FileMode.Open, FileAccess.Read, FileShare.Read, 131072, FileOptions.Asynchronous) : null;
        await using var dest = new FileStream(output, FileMode.Create, FileAccess.Write, FileShare.None, 131072, true);
        dest.SetLength(op.New.AssetSize);
        foreach (var chunk in op.New.Chunks)
        {
            var reused = op.Old?.Chunks.FirstOrDefault(c => c.DecompressedMd5.Equals(chunk.DecompressedMd5, StringComparison.OrdinalIgnoreCase));
            byte[] plain;
            if (reused is not null && source is not null)
            {
                if (reused.DecompressedSize != chunk.DecompressedSize) throw new InvalidDataException("复用块长度不一致");
                plain = new byte[checked((int)reused.DecompressedSize)]; source.Position = reused.OnFileOffset; await source.ReadExactlyAsync(plain).ConfigureAwait(false);
            }
            else
            {
                byte[] compressed = await File.ReadAllBytesAsync(Path.Combine(chunksDir, chunk.Name)).ConfigureAwait(false);
                using var d = new Decompressor(); plain = d.Unwrap(compressed).ToArray();
            }
            if (!Convert.ToHexString(MD5.HashData(plain)).Equals(chunk.DecompressedMd5, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException($"块 MD5 不符 {chunk.Name}");
            dest.Position = chunk.OnFileOffset; await dest.WriteAsync(plain).ConfigureAwait(false);
        }
        await dest.FlushAsync().ConfigureAwait(false); dest.Close();
        if (new FileInfo(output).Length != op.New.AssetSize || await Md5FileAsync(output).ConfigureAwait(false) != op.New.Md5.ToLowerInvariant())
            throw new InvalidDataException($"重建文件校验失败 {op.New.Name}");
        Console.Error.WriteLine($"verified {op.New.Name} ({op.New.AssetSize} bytes)");
    }

    private static async Task<string> Md5FileAsync(string path)
    {
        await using var s = File.OpenRead(path); return Convert.ToHexString(await MD5.HashDataAsync(s).ConfigureAwait(false)).ToLowerInvariant();
    }

    private static async Task<string> CommitAsync(string game, string cache, string direction, string targetRoot, ManifestAsset[] oldAssets, ManifestAsset[] newAssets)
    {
        // Every commit keeps its own immutable rollback snapshot. Chunks and
        // verified target files remain shared/reusable in the cache root.
        string backup = Path.Combine(cache, "backups", DateTime.Now.ToString("yyyyMMdd-HHmmssfff"));
        Directory.CreateDirectory(backup);
        string configPath = Path.Combine(game, "config.ini"); string configBackup = Path.Combine(backup, "config.ini.before-conversion");
        byte[] originalConfig = await File.ReadAllBytesAsync(configPath).ConfigureAwait(false);
        var moved = new List<ManifestAsset>(); var restored = new List<string>();
        bool toGlobal = direction == "cn-to-os";
        try
        {
            foreach (var old in oldAssets.DistinctBy(a => a.Name, StringComparer.OrdinalIgnoreCase))
            {
                string src = Path.Combine(game, old.Name.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(src)) throw new FileNotFoundException("缺少源资产，拒绝提交", old.Name);
                string dst = Path.Combine(backup, old.Name.Replace('/', Path.DirectorySeparatorChar)); Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                MoveFileAcrossVolumes(src, dst); moved.Add(old);
            }
            string oldData = Path.Combine(game, toGlobal ? "YuanShen_Data" : "GenshinImpact_Data");
            string newData = Path.Combine(game, toGlobal ? "GenshinImpact_Data" : "YuanShen_Data");
            // Bilibili channel payload is not part of the official global tree. Quarantine it.
            foreach (string residue in new[] { "PCGameSDK.dll", "BLPlatform64" })
            {
                string p = Path.Combine(oldData, "Plugins", residue);
                if (File.Exists(p) || Directory.Exists(p)) { string d = Path.Combine(cache, "residue", residue); Directory.CreateDirectory(Path.GetDirectoryName(d)!); if (Directory.Exists(p)) MoveDirectoryAcrossVolumes(p, d); else MoveFileAcrossVolumes(p, d); }
            }
            Directory.Move(oldData, newData);
            foreach (var target in newAssets)
            {
                string src = Path.Combine(targetRoot, target.Name.Replace('/', Path.DirectorySeparatorChar));
                string dst = Path.Combine(game, target.Name.Replace('/', Path.DirectorySeparatorChar)); Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                File.Copy(src, dst, false); restored.Add(dst);
            }
            File.WriteAllBytes(configBackup, originalConfig);
            string text = Encoding.UTF8.GetString(originalConfig);
            foreach (var (key, value) in new[] { ("channel", "1"), ("sub_channel", toGlobal ? "0" : "1"), ("cps", "mihoyo") })
            {
                string pattern = $@"(?m)^{key}=[^\r\n]*"; if (!System.Text.RegularExpressions.Regex.IsMatch(text, pattern)) throw new InvalidDataException("config.ini 缺少 " + key);
                text = System.Text.RegularExpressions.Regex.Replace(text, pattern, $"{key}={value}");
            }
            await File.WriteAllTextAsync(configPath, text, new UTF8Encoding(false)).ConfigureAwait(false);
            string marker = Path.Combine(newData, "Persistent", "ChannelName");
            if (File.Exists(marker)) await File.WriteAllTextAsync(marker, toGlobal ? "OSRELWin" : "CNRELWin", Encoding.ASCII).ConfigureAwait(false);
            return backup;
        }
        catch
        {
            foreach (string dst in restored) if (File.Exists(dst)) File.Delete(dst);
            string restoreDir = Path.Combine(game, toGlobal ? "YuanShen_Data" : "GenshinImpact_Data"), newDir = Path.Combine(game, toGlobal ? "GenshinImpact_Data" : "YuanShen_Data");
            if (Directory.Exists(newDir) && !Directory.Exists(restoreDir)) Directory.Move(newDir, restoreDir);
            foreach (string residue in new[] { "PCGameSDK.dll", "BLPlatform64" })
            {
                string r = Path.Combine(cache, "residue", residue), original = Path.Combine(restoreDir, "Plugins", residue);
                if (File.Exists(r) || Directory.Exists(r)) { if (Directory.Exists(r)) { if (Directory.Exists(original)) Directory.Delete(original, true); MoveDirectoryAcrossVolumes(r, original); } else MoveFileAcrossVolumes(r, original); }
            }
            foreach (var old in moved.Reverse<ManifestAsset>())
            {
                string b = Path.Combine(backup, old.Name.Replace('/', Path.DirectorySeparatorChar)); string orig = Path.Combine(game, old.Name.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(b)) { Directory.CreateDirectory(Path.GetDirectoryName(orig)!); MoveFileAcrossVolumes(b, orig); }
            }
            await File.WriteAllBytesAsync(configPath, originalConfig).ConfigureAwait(false);
            throw;
        }
    }

    private static string? Arg(string[] args, string name) { int i = Array.FindIndex(args, a => a.Equals(name, StringComparison.OrdinalIgnoreCase)); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }

    private static async Task<byte[]> GetBytesWithRetryAsync(HttpClient http, string url)
    {
        for (int attempt = 1; ; attempt++)
        {
            try { return await http.GetByteArrayAsync(url).ConfigureAwait(false); }
            catch (Exception ex) when (attempt < 4 && ex is HttpRequestException or TaskCanceledException)
            {
                Console.Error.WriteLine($"官方资源连接重试 {attempt}/3：目标主机暂时无响应，1 秒后重试…");
                await Task.Delay(TimeSpan.FromSeconds(1), CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                throw new InvalidOperationException("官方资源下载失败：连接超时或无响应。下载国际服文件需要能访问官方境外 CDN；请开启 VPN 并切换到 Windows 系统代理模式，或检查防火墙后重试。已下载并校验的块会保留，可断点继续。原有错误：" + ex.Message, ex);
            }
        }
    }

    private static string sourceBuildTag(bool toGlobal, string cnTag, string osTag) => toGlobal ? cnTag : osTag;

    private static string ReadInstalledVersion(string game)
    {
        string config = Path.Combine(game, "config.ini");
        foreach (string raw in File.ReadLines(config))
        {
            string line = raw.Trim(); if (!line.StartsWith("game_version=", StringComparison.OrdinalIgnoreCase)) continue;
            string value = line["game_version=".Length..].Trim();
            if (!Version.TryParse(value, out _)) throw new InvalidDataException("config.ini game_version 无效: " + value);
            return value;
        }
        foreach (string dir in new[] { "YuanShen_Data", "GenshinImpact_Data" })
        {
            string marker = Path.Combine(game, dir, "Persistent", "ScriptVersion");
            if (File.Exists(marker)) { string value = File.ReadAllText(marker).Trim(); if (Version.TryParse(value, out _)) return value; }
        }
        throw new InvalidDataException("无法动态读取本地游戏版本（game_version / ScriptVersion）。");
    }

    private static void MoveFileAcrossVolumes(string source, string destination)
    {
        if (Path.GetPathRoot(source)!.Equals(Path.GetPathRoot(destination), StringComparison.OrdinalIgnoreCase)) { File.Move(source, destination, true); return; }
        File.Copy(source, destination, true);
        if (new FileInfo(source).Length != new FileInfo(destination).Length) { File.Delete(destination); throw new IOException("跨卷备份复制长度不一致：" + source); }
        File.Delete(source);
    }

    private static void MoveDirectoryAcrossVolumes(string source, string destination)
    {
        if (Path.GetPathRoot(source)!.Equals(Path.GetPathRoot(destination), StringComparison.OrdinalIgnoreCase)) { Directory.Move(source, destination); return; }
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories).ToArray())
        {
            string rel = Path.GetRelativePath(source, file), dst = Path.Combine(destination, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!); MoveFileAcrossVolumes(file, dst);
        }
        Directory.Delete(source, true);
    }
}
