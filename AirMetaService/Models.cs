using System.Text.Json.Serialization;

namespace Fluent.RRA.Air.Meta;

internal sealed class ApiEnvelope<T>
{
    [JsonPropertyName("retcode")] public int Retcode { get; set; }
    [JsonPropertyName("message")] public string Message { get; set; } = "";
    [JsonPropertyName("data")] public T? Data { get; set; }
}

internal sealed class BranchData
{
    [JsonPropertyName("game_branches")] public List<GameBranch> GameBranches { get; set; } = [];
}

internal sealed class GameBranch
{
    [JsonPropertyName("game")] public GameInfo? Game { get; set; }
    [JsonPropertyName("main")] public BranchCredentials? Main { get; set; }
    [JsonPropertyName("pre_download")] public BranchCredentials? PreDownload { get; set; }
}

internal sealed class GameInfo
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("biz")] public string Biz { get; set; } = "";
}

internal sealed class BranchCredentials
{
    [JsonPropertyName("package_id")] public string PackageId { get; set; } = "";
    [JsonPropertyName("branch")] public string Branch { get; set; } = "";
    [JsonPropertyName("password")] public string Password { get; set; } = "";
    [JsonPropertyName("tag")] public string Tag { get; set; } = "";
    [JsonPropertyName("diff_tags")] public List<string>? DiffTags { get; set; }
    [JsonPropertyName("categories")] public List<BranchCategory>? Categories { get; set; }
}

internal sealed class BranchCategory
{
    [JsonPropertyName("category_id")] public string CategoryId { get; set; } = "";
    [JsonPropertyName("matching_field")] public string MatchingField { get; set; } = "";
}

internal sealed class SophonBuild
{
    [JsonPropertyName("build_id")] public string BuildId { get; set; } = "";
    [JsonPropertyName("tag")] public string Tag { get; set; } = "";
    [JsonPropertyName("manifests")] public List<SophonManifest> Manifests { get; set; } = [];
}

internal sealed class SophonManifest
{
    [JsonPropertyName("category_id")] public string CategoryId { get; set; } = "";
    [JsonPropertyName("category_name")] public string CategoryName { get; set; } = "";
    [JsonPropertyName("matching_field")] public string MatchingField { get; set; } = "";
    [JsonPropertyName("manifest")] public ManifestInfo? Manifest { get; set; }
    [JsonPropertyName("stats")] public ManifestStats? Stats { get; set; }
    [JsonPropertyName("deduplicated_stats")] public ManifestStats? DeduplicatedStats { get; set; }
    [JsonPropertyName("manifest_download")] public DownloadInfo? ManifestDownload { get; set; }
    [JsonPropertyName("chunk_download")] public DownloadInfo? ChunkDownload { get; set; }
}

internal sealed class ManifestInfo
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("checksum")] public string Checksum { get; set; } = "";
    [JsonConverter(typeof(FlexibleInt64Converter))]
    [JsonPropertyName("compressed_size")] public long CompressedSize { get; set; }
    [JsonConverter(typeof(FlexibleInt64Converter))]
    [JsonPropertyName("uncompressed_size")] public long UncompressedSize { get; set; }
}

internal sealed class ManifestStats
{
    [JsonConverter(typeof(FlexibleInt64Converter))]
    [JsonPropertyName("compressed_size")] public long CompressedSize { get; set; }
    [JsonConverter(typeof(FlexibleInt64Converter))]
    [JsonPropertyName("uncompressed_size")] public long UncompressedSize { get; set; }
    [JsonConverter(typeof(FlexibleUInt32Converter))]
    [JsonPropertyName("file_count")] public uint FileCount { get; set; }
    [JsonConverter(typeof(FlexibleUInt32Converter))]
    [JsonPropertyName("chunk_count")] public uint ChunkCount { get; set; }
}

internal sealed class DownloadInfo
{
    [JsonPropertyName("url_prefix")] public string UrlPrefix { get; set; } = "";
    [JsonPropertyName("url_suffix")] public string UrlSuffix { get; set; } = "";
    [JsonPropertyName("encryption")] public uint Encryption { get; set; }
    [JsonPropertyName("compression")] public uint Compression { get; set; }
}

internal sealed class SophonPatchBuild
{
    [JsonPropertyName("build_id")] public string BuildId { get; set; } = "";
    [JsonPropertyName("patch_id")] public string PatchId { get; set; } = "";
    [JsonPropertyName("tag")] public string Tag { get; set; } = "";
    [JsonPropertyName("manifests")] public List<SophonPatchManifest> Manifests { get; set; } = [];
}

internal sealed class SophonPatchManifest
{
    [JsonPropertyName("category_id")] public string CategoryId { get; set; } = "";
    [JsonPropertyName("category_name")] public string CategoryName { get; set; } = "";
    [JsonPropertyName("matching_field")] public string MatchingField { get; set; } = "";
    [JsonPropertyName("manifest")] public ManifestInfo? Manifest { get; set; }
    [JsonPropertyName("manifest_download")] public DownloadInfo? ManifestDownload { get; set; }
    [JsonPropertyName("diff_download")] public DownloadInfo? DiffDownload { get; set; }
    [JsonPropertyName("stats")] public Dictionary<string, ManifestStats>? Stats { get; set; }
}

internal sealed record LocalGameInfo(
    string Path, bool Exists, long FileSize, string Sha256, string ConfigVersion,
    string Channel, string SubChannel, bool SupportedKnownProfile, string SupportMessage);

internal sealed record BranchSummary(
    string Kind, string Tag, string Branch, string PackageId, string[] DiffTags,
    SelectedCategory[] Categories);

internal sealed record SelectedCategory(string CategoryId, string MatchingField);

internal sealed record CategorySummary(
    string CategoryId, string CategoryName, string MatchingField, string ManifestId, string ManifestChecksum,
    long ManifestCompressedSize, long ManifestUncompressedSize, ManifestStats? Stats, ManifestStats? DeduplicatedStats);

internal sealed record RemoteBuildSummary(
    string Region, string Kind, string BuildId, string Tag, bool HasManifestDownloadDescriptor,
    bool HasChunkDownloadDescriptor, CategorySummary[] Manifests);

internal sealed record StatusReport(
    LocalGameInfo Local, string Region, string GameId, string RemoteMainTag, string[] RemoteMainDiffTags,
    string? PreDownloadTag, string UpdateRelation, RemoteBuildSummary? RemoteBuild, string[] Warnings);
