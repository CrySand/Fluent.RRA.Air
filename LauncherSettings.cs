namespace Fluent.RRA.Air;

/// <summary>Small settings surface for Fluent.RRA Air: only game path, selected channel and cosmetics.</summary>
internal sealed class LauncherSettings
{
    public string GamePath { get; set; } = "";
    public int ServerIndex { get; set; } = 1;
    public string ServerBranch { get; set; } = "cn-official-official";
    public string Language { get; set; } = "zh-CN";
    public string BackdropMaterial { get; set; } = "mica";
    public string AppearanceMode { get; set; } = "light";
    public int WindowMode { get; set; }
    public bool OverrideResolution { get; set; }
    public double Width { get; set; } = 1920;
    public double Height { get; set; } = 1080;

    public void Normalize()
    {
        GamePath = (GamePath ?? "").Trim();
        Width = double.IsFinite(Width) ? Math.Clamp(Width, 320, 7680) : 1920;
        Height = double.IsFinite(Height) ? Math.Clamp(Height, 180, 4320) : 1080;
        WindowMode = Math.Clamp(WindowMode, 0, 4);
        ServerIndex = Math.Clamp(ServerIndex, 0, 3);
        Language = Language is "en-US" or "ja-JP" ? Language : "zh-CN";
        BackdropMaterial = BackdropMaterial is "micaAlt" or "acrylic" ? BackdropMaterial : "mica";
        AppearanceMode = AppearanceMode is "system" or "light" or "dark" ? AppearanceMode : "light";
        if (string.IsNullOrWhiteSpace(ServerBranch))
        {
            ServerBranch = ServerIndex switch
            {
                0 => "auto",
                2 => "cn-bilibili-default",
                3 => "global-official-default",
                _ => "cn-official-official",
            };
        }
    }

    public static string FilePath => Path.Combine(AppContext.BaseDirectory, "Fluent.RRA.Air.settings.json");
}

internal sealed record Choice(string Label, int Value);
internal sealed record ServerChoice(string Label, int Kind, string Id, bool Enabled, string Reason = "");
internal sealed record LanguageChoice(string Label, string Code);
