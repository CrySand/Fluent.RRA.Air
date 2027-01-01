using Fluent.RRA.Air.Core.Models;
using Fluent.RRA.Air.Core.Settings;

namespace Fluent.RRA.Air.Core.Modules.Display;

/// <summary>Owns window modes, resolution presets, normalization and launch-argument rules.</summary>
public sealed class DisplayModule
{
    private static readonly WindowModeOption[] WindowModeOptions =
    [
        new(WindowMode.Keep, "不调整（沿用游戏设置）"),
        new(WindowMode.Windowed, "窗口化"),
        new(WindowMode.Borderless, "无边框窗口"),
        new(WindowMode.Fullscreen, "全屏"),
        new(WindowMode.ExclusiveFullscreen, "独占全屏"),
    ];

    private static readonly ResolutionPreset[] ResolutionPresets =
    [
        new("1280 × 720", 1280, 720),
        new("1366 × 768", 1366, 768),
        new("1600 × 900", 1600, 900),
        new("1920 × 1080", 1920, 1080),
        new("2560 × 1440", 2560, 1440),
        new("3840 × 2160", 3840, 2160),
        new("自定义", 0, 0),
    ];

    public IReadOnlyList<WindowModeOption> WindowModes => WindowModeOptions;
    public IReadOnlyList<ResolutionPreset> Presets => ResolutionPresets;

    public DisplayProfile FromSettings(LauncherSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return Normalize(new DisplayProfile(
            settings.WindowMode,
            settings.OverrideResolution,
            settings.Width,
            settings.Height));
    }

    public DisplayProfile Normalize(DisplayProfile profile)
    {
        int mode = Math.Clamp(profile.WindowMode, 0, WindowModeOptions.Length - 1);
        double width = double.IsFinite(profile.Width) ? Math.Clamp(profile.Width, 320, 7680) : 1920;
        double height = double.IsFinite(profile.Height) ? Math.Clamp(profile.Height, 180, 4320) : 1080;
        return new DisplayProfile(mode, profile.OverrideResolution, width, height);
    }

    public void ApplyToSettings(DisplayProfile profile, LauncherSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var normalized = Normalize(profile);
        settings.WindowMode = normalized.WindowMode;
        settings.OverrideResolution = normalized.OverrideResolution;
        settings.Width = normalized.Width;
        settings.Height = normalized.Height;
    }

    public int MatchingPresetIndex(DisplayProfile profile)
    {
        var normalized = Normalize(profile);
        for (int i = 0; i < ResolutionPresets.Length - 1; i++)
        {
            if (Math.Abs(ResolutionPresets[i].Width - normalized.Width) < 0.5 &&
                Math.Abs(ResolutionPresets[i].Height - normalized.Height) < 0.5)
            {
                return i;
            }
        }
        return ResolutionPresets.Length - 1;
    }

    /// <summary>Builds the same game launch arguments that the native Host consumes.</summary>
    public string[] BuildArguments(DisplayProfile profile)
    {
        var normalized = Normalize(profile);
        var parts = new List<string>();
        switch ((WindowMode)normalized.WindowMode)
        {
            case WindowMode.Windowed:
                parts.Add("-screen-fullscreen 0");
                break;
            case WindowMode.Borderless:
                parts.Add("-popupwindow");
                parts.Add("-screen-fullscreen 0");
                break;
            case WindowMode.Fullscreen:
                parts.Add("-screen-fullscreen 1");
                break;
            case WindowMode.ExclusiveFullscreen:
                parts.Add("-window-mode exclusive");
                parts.Add("-screen-fullscreen 1");
                break;
        }
        if (normalized.OverrideResolution)
        {
            parts.Add($"-screen-width {(int)normalized.Width}");
            parts.Add($"-screen-height {(int)normalized.Height}");
        }
        return parts.ToArray();
    }
}
