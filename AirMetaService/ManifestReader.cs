using System.Security.Cryptography;
using ZstdSharp;

namespace Fluent.RRA.Air.Meta;

internal sealed record Phase2Limits(long MaxCompressedBytes, long MaxUncompressedBytes);
internal sealed record VerifiedManifest(ManifestDecodeSummary Summary, ParsedManifest Parsed);

/// <summary>Fetches (or reloads) an official manifest, verifies its bounds/MD5/schema, and optionally caches only compressed bytes.</summary>
internal static class ManifestReader
{
    public static async Task<ManifestDecodeSummary> FetchAndDecodeAsync(
        OfficialMetadataClient client, string region, string categoryId, string cacheDirectory, Phase2Limits limits, CancellationToken token = default)
        => (await ReadVerifiedAsync(client, region, categoryId, cacheDirectory, limits, true, token).ConfigureAwait(false)).Summary;

    /// <summary>Phase 3 uses allowDownload=false: verify and parse only a previously cached compressed manifest.</summary>
    public static async Task<VerifiedManifest> ReadVerifiedAsync(
        OfficialMetadataClient client, string region, string categoryId, string cacheDirectory, Phase2Limits limits, bool allowDownload, CancellationToken token = default)
    {
        var profile = OfficialMetadataClient.GetProfile(region);
        var (_, build) = await client.GetBuildWithDescriptorsAsync(region, "main", token).ConfigureAwait(false);
        var descriptor = build.Manifests.SingleOrDefault(m => m.CategoryId == categoryId)
            ?? throw new ArgumentException($"官方 build 不包含类别 {categoryId}");
        var manifest = descriptor.Manifest ?? throw new InvalidDataException("manifest 描述符缺失");
        if (manifest.CompressedSize <= 0 || manifest.UncompressedSize <= 0 || manifest.UncompressedSize > int.MaxValue)
            throw new InvalidDataException("官方 manifest 大小不在支持范围");
        if (manifest.CompressedSize > limits.MaxCompressedBytes) throw new InvalidDataException($"manifest 声明压缩大小 {manifest.CompressedSize} 超过上限 {limits.MaxCompressedBytes}");
        if (manifest.UncompressedSize > limits.MaxUncompressedBytes) throw new InvalidDataException($"manifest 声明解压大小 {manifest.UncompressedSize} 超过上限 {limits.MaxUncompressedBytes}");
        if (manifest.Checksum.Length != 32 || !manifest.Checksum.All(Uri.IsHexDigit))
            throw new InvalidDataException("官方 manifest MD5 字段格式无效");
        string cacheRoot = Path.GetFullPath(cacheDirectory);
        string safeCategory = new(descriptor.CategoryId.Where(char.IsLetterOrDigit).ToArray());
        string safeId = Path.GetFileName(manifest.Id);
        if (string.IsNullOrWhiteSpace(safeId) || safeId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || safeId.Contains(".."))
            throw new InvalidDataException("manifest id 不能安全用作缓存文件名");
        string directory = Path.Combine(cacheRoot, "manifests", profile.Key, safeCategory);
        string finalPath = Path.Combine(directory, safeId + ".manifest.zst");

        byte[] compressed;
        if (allowDownload)
        {
            var download = descriptor.ManifestDownload ?? throw new InvalidOperationException("当前 build 未提供 manifest_download");
            if (string.IsNullOrWhiteSpace(download.UrlPrefix) || !download.UrlPrefix.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("manifest_download.url_prefix 不是 HTTPS");
            string url = $"{download.UrlPrefix.TrimEnd('/')}/{manifest.Id}" + (string.IsNullOrEmpty(download.UrlSuffix) ? "" : "?" + download.UrlSuffix);
            compressed = await client.DownloadBoundedAsync(region, url, Math.Min(limits.MaxCompressedBytes, manifest.CompressedSize), token).ConfigureAwait(false);
        }
        else
        {
            if (!File.Exists(finalPath))
                throw new InvalidOperationException($"manifest 缓存不存在，请先运行 Phase 2 manifest 命令：{finalPath}");
            compressed = await File.ReadAllBytesAsync(finalPath, token).ConfigureAwait(false);
            if (compressed.LongLength > limits.MaxCompressedBytes)
                throw new InvalidDataException($"缓存的 manifest 压缩大小 {compressed.LongLength} 超过上限 {limits.MaxCompressedBytes}");
            if (compressed.LongLength != manifest.CompressedSize)
                throw new InvalidDataException($"缓存的 manifest 压缩大小 {compressed.LongLength} 与官方声明 {manifest.CompressedSize} 不一致");
        }
        byte[] plain;
        try
        {
            using var decompressor = new Decompressor();
            Span<byte> result = decompressor.Unwrap(compressed, checked((int)manifest.UncompressedSize));
            if (result.Length != manifest.UncompressedSize)
                throw new InvalidDataException($"Zstd 解压长度 {result.Length} 与官方声明 {manifest.UncompressedSize} 不一致");
            plain = result.ToArray();
        }
        catch (ZstdException ex) { throw new InvalidDataException("Zstandard 解压失败或超过声明上限: " + ex.Message); }
        catch (ArgumentException ex) { throw new InvalidDataException("Zstandard 解压参数/长度无效: " + ex.Message); }

        string actualMd5 = Convert.ToHexString(MD5.HashData(plain)).ToLowerInvariant();
        if (!actualMd5.Equals(manifest.Checksum, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"manifest MD5 校验失败：期望 {manifest.Checksum}，实际 {actualMd5}");

        var parsed = SophonManifestParser.Parse(plain);
        int chunks = parsed.Assets.Sum(a => a.Chunks.Length);
        long assetBytes = 0, onDisk = 0, decompressed = 0;
        int emptyNames = 0, negative = 0;
        foreach (var asset in parsed.Assets)
        {
            if (string.IsNullOrWhiteSpace(asset.Name)) emptyNames++;
            if (asset.AssetSize < 0) negative++;
            assetBytes = checked(assetBytes + asset.AssetSize);
            foreach (var chunk in asset.Chunks)
            {
                if (string.IsNullOrWhiteSpace(chunk.Name)) emptyNames++;
                if (chunk.CompressedSize < 0 || chunk.DecompressedSize < 0 || chunk.OnFileOffset < 0) negative++;
                onDisk = checked(onDisk + chunk.CompressedSize);
                decompressed = checked(decompressed + chunk.DecompressedSize);
            }
        }
        bool countsMatch = descriptor.Stats is not null && parsed.Assets.Length == descriptor.Stats.FileCount && chunks == descriptor.Stats.ChunkCount;
        if (emptyNames != 0 || negative != 0 || !countsMatch)
            throw new InvalidDataException($"manifest 结构校验失败：emptyNames={emptyNames}, negative={negative}, metadataCountMatch={countsMatch}, assets={parsed.Assets.Length}, chunks={chunks}");

        if (allowDownload)
        {
            Directory.CreateDirectory(directory);
            string tempPath = finalPath + "." + Environment.ProcessId + ".tmp";
            await File.WriteAllBytesAsync(tempPath, compressed, token).ConfigureAwait(false);
            File.Move(tempPath, finalPath, true);
        }
        var summary = new ManifestDecodeSummary(profile.Key, descriptor.CategoryId, descriptor.CategoryName, manifest.Id, manifest.Checksum, actualMd5,
            true, compressed.LongLength, manifest.CompressedSize, plain.Length, manifest.UncompressedSize,
            parsed.Assets.Length, chunks, assetBytes, onDisk, decompressed, countsMatch, emptyNames, negative,
            finalPath, "READ-ONLY: only compressed manifest bytes were cached; game directory untouched; no chunk downloaded");
        return new(summary, parsed);
    }
}
