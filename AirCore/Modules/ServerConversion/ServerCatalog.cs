using Fluent.RRA.Air.Core.Models;

namespace Fluent.RRA.Air.Core.Modules.ServerConversion;

/// <summary>Single source of truth for server ids, labels, executables and legacy aliases.</summary>
public static class ServerCatalog
{
    public static IReadOnlyList<ServerOption> Options { get; } =
    [
        new(ServerKind.Auto, "auto", "自动（不修改渠道）", "自动（保持 config.ini）", true),
        new(ServerKind.OfficialChina, "cn-official-official", "官方服 | Official | Official", "官方服（国服）", true),
        new(ServerKind.BilibiliChina, "cn-bilibili-default", "渠道服 | Bili | Default", "渠道服（Bilibili）", true),
        new(ServerKind.Global, "global-official-default", "国际服 | Official | Default", "国际服（Global）", true),
    ];

    public static ServerOption Get(ServerKind kind) =>
        Options.FirstOrDefault(o => o.Kind == kind) ?? Options[0];

    public static ServerOption? FindByBranch(string? branch)
    {
        string normalized = NormalizeBranch(branch);
        return Options.FirstOrDefault(o => o.Id.Equals(normalized, StringComparison.OrdinalIgnoreCase));
    }

    public static string NormalizeBranch(string? branch)
    {
        if (string.IsNullOrWhiteSpace(branch)) return "cn-official-official";
        return branch.Equals("cn-official-default", StringComparison.OrdinalIgnoreCase)
            ? "cn-official-official"
            : branch.Trim();
    }

    public static string DefaultBranch(ServerKind kind) => Get(kind).Id;

    public static string LabelKey(ServerKind kind) => Get(kind).DisplayLabelKey;

    public static string ChoiceLabelKey(ServerKind kind) => Get(kind).ChoiceLabelKey;

    public static string? ExecutableName(ServerKind kind) => kind switch
    {
        ServerKind.OfficialChina => "YuanShen.exe",
        ServerKind.BilibiliChina => "YuanShen.exe",
        ServerKind.Global => "GenshinImpact.exe",
        _ => null,
    };
}
