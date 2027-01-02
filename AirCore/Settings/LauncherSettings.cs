namespace Fluent.RRA.Air.Core.Settings;

/// <summary>
/// Settings schema kept byte-for-byte compatible with Fluent.RRA Air v0.1.x.
/// Existing users keep their Fluent.RRA.Air.settings.json without migration.
/// </summary>
public sealed class LauncherSettings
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
    public string CachedOfficialVersion { get; set; } = "";

    public void Normalize()
    {
        GamePath = (GamePath ?? "").Trim();
        CachedOfficialVersion = (CachedOfficialVersion ?? "").Trim();
        Width = double.IsFinite(Width) ? Math.Clamp(Width, 320, 7680) : 1920;
        Height = double.IsFinite(Height) ? Math.Clamp(Height, 180, 4320) : 1080;
        WindowMode = Math.Clamp(WindowMode, 0, 4);
        ServerIndex = Math.Clamp(ServerIndex, 0, 3);
        Language = Language is "en-US" or "ja-JP" ? Language : "zh-CN";
        BackdropMaterial = BackdropMaterial is "micaAlt" or "acrylic" ? BackdropMaterial : "mica";
        AppearanceMode = AppearanceMode is "system" or "light" or "dark" ? AppearanceMode : "light";
        if (ServerBranch == "cn-official-default") ServerBranch = "cn-official-official";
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

    public static string DefaultFilePath => Path.Combine(AppContext.BaseDirectory, "Fluent.RRA.Air.settings.json");
}
