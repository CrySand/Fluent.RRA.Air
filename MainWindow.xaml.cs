using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Text;
using System.Text.Json;
using Windows.Graphics;
using Windows.Storage.Pickers;
using Windows.UI;
using WinRT.Interop;

namespace Fluent.RRA.Air;

public sealed partial class MainWindow : Window
{
    private const int MaxLogCharacters = 128 * 1024;
    private const int DefaultWindowWidth = 1280;
    private const int DefaultWindowHeight = 720;
    private const int MinimumWindowWidth = 1152;
    private const int MinimumWindowHeight = 648;
    private static readonly LanguageChoice[] LanguageChoices =
    [
        new("简体中文", "zh-CN"), new("English", "en-US"), new("日本語", "ja-JP"),
    ];
    private static readonly string[] MaterialKeys = ["mica", "micaAlt", "acrylic"];
    private static readonly string[] ThemeKeys = ["system", "light", "dark"];
    private static readonly Choice[] WindowModes =
    [
        new("不调整（沿用游戏设置）", 0), new("窗口化", 1), new("无边框窗口", 2), new("全屏", 3), new("独占全屏", 4),
    ];
    private static readonly (string Label, double Width, double Height)[] Presets =
    [
        ("1280 × 720", 1280, 720), ("1366 × 768", 1366, 768), ("1600 × 900", 1600, 900),
        ("1920 × 1080", 1920, 1080), ("2560 × 1440", 2560, 1440), ("3840 × 2160", 3840, 2160), ("自定义", 0, 0),
    ];
    private static readonly Dictionary<string, (string Dark, string Light)> ThemePalette = new()
    {
        ["AppTextBrush"] = ("#F7F4FF", "#2D1B33"),
        ["AppSecondaryTextBrush"] = ("#C5C3E8", "#5D3A62"),
        ["AppTertiaryTextBrush"] = ("#AAA9D2", "#6A4A70"),
        ["AppDisabledTextBrush"] = ("#7E7FAB", "#876482"),
        ["AppAccentBrush"] = ("#C4B5FF", "#8A326B"),
        ["AppRoseAccentBrush"] = ("#8ADFF8", "#9B5FC0"),
        ["AppRoseAccentHoverBrush"] = ("#A9EBFF", "#B077D4"),
        ["AppRoseAccentPressedBrush"] = ("#73D0EC", "#8549AD"),
        ["AppRoseAccentDisabledBrush"] = ("#668ADFF8", "#739B5FC0"),
        ["AppOnAccentTextBrush"] = ("#12152D", "#FFFFFF"),
        ["AppOnAccentDisabledBrush"] = ("#9912152D", "#CCFFFFFF"),
        ["AppCardBrush"] = ("#38C7C2FF", "#D1FFFAFC"),
        ["AppCardBorderBrush"] = ("#4DB9B4FF", "#66C482A9"),
        ["AppInfoBannerBrush"] = ("#339D8CFF", "#D1E1C9F4"),
        ["AppInfoBorderBrush"] = ("#809D8CFF", "#80BFA0E0"),
        ["AppInfoTextBrush"] = ("#E6DEFF", "#55336F"),
        ["AppLogBackgroundBrush"] = ("#99131830", "#E6FFFAFD"),
        ["AppLogBorderBrush"] = ("#4D9CA8E8", "#80C482A9"),
        ["AppLogTextBrush"] = ("#E9E7FA", "#2D1B33"),
        ["AppLogSelectionBrush"] = ("#998779EB", "#B3A95A9C"),
        ["AppNoticeBackgroundBrush"] = ("#2EFFB84D", "#FFFFF0D8"),
        ["AppNoticeBorderBrush"] = ("#66FFC857", "#CCE6AA5C"),
        ["AppNoticeTextBrush"] = ("#FFE2B5", "#70400C"),
        ["AppDangerBackgroundBrush"] = ("#33FF6B8E", "#FFFFEDF3"),
        ["AppDangerBorderBrush"] = ("#99FF8CA8", "#CCDB7BA0"),
        ["AppDangerTextBrush"] = ("#FFD6DE", "#A13055"),
        ["AppActionBackgroundBrush"] = ("#A99BFF", "#B05073"),
        ["AppActionHoverBackgroundBrush"] = ("#BBAEFF", "#9F4468"),
        ["AppActionPressedBackgroundBrush"] = ("#8878EB", "#8B365A"),
        ["AppTabBackgroundBrush"] = ("#4DA99BFF", "#57A780D0"),
        ["AppTabHoverBackgroundBrush"] = ("#73A99BFF", "#80A780D0"),
        ["AppTabSelectedBackgroundBrush"] = ("#A99BFF", "#B05073"),
        ["AppTabSelectedForegroundBrush"] = ("#12152D", "#FFFFFF"),
        ["AppIconHoverBackgroundBrush"] = ("#33C7C2FF", "#33A780D0"),
        ["AppIconPressedBackgroundBrush"] = ("#52B7B4FF", "#52A780D0"),
        ["AppControlFillBrush"] = ("#CC1A2145", "#D9FFFAFC"),
        ["AppControlFillSecondaryBrush"] = ("#E6222B58", "#F2FFFCFF"),
        ["AppControlFillTertiaryBrush"] = ("#F2262D62", "#FFFFFAFF"),
        ["AppControlFillDisabledBrush"] = ("#991A2040", "#80F2DDE9"),
        ["AppControlFillInputActiveBrush"] = ("#F21D2450", "#FFFFFCFF"),
        ["AppControlBorderBrush"] = ("#4DB9B4FF", "#73B17198"),
        ["AppControlStrongFillBrush"] = ("#8580B5", "#B79CBD"),
        ["AppPopupBackgroundBrush"] = ("#1C1840", "#FFFFF8FD"),
        ["AppDialogSmokeBrush"] = ("#B30A0D20", "#6633213F"),
        ["AppScrollTrackBrush"] = ("#339D8CFF", "#40B993D6"),
    };
    private static readonly string[] LightBackdrop = ["#F7FDF2F7", "#F7F3D1E3", "#F7E1C1E8"];
    private static readonly string[] DarkBackdrop = ["#F70A1428", "#F71B2354", "#F7392054"];
    private static readonly Choice[] Servers =
    [
        new("自动（保持 config.ini）", 0),
        new("官方服（国服）", 1),
        new("渠道服（Bilibili）", 2),
        new("国际服（Global）", 3),
    ];
    private static readonly ServerChoice[] ServerChoices =
    [
        new("自动 · 不修改渠道", 0, "auto", true),
        new("官服 · Official", 1, "cn-official-official", true),
        new("B服 · Bilibili", 2, "cn-bilibili-default", true),
        new("国际服 · Global", 3, "global-official-default", true),
    ];

    private readonly LauncherSettings settings = new();
    private readonly StringBuilder logBuffer = new();
    private HostIpcClient? ipc;
    private DispatcherTimer? pollTimer;
    private CancellationTokenSource? conversionCancellation;
    private bool loading = true;
    private bool updatingPreset;
    private bool logFlushScheduled;
    private bool running;
    private bool startInProgress;
    private bool pollBusy;
    private bool adjustingAspect;
    private bool windowClosed;
    private bool launchInputsEnabled = true;
    private bool serverConvertBusy;
    private bool serverProfileReady;
    private bool serverProfileGlobalConversionAvailable;
    private string serverProfileGlobalConversionReason = "正在检查国际服客户端转换资料…";
    private string? serverProfileFeedback;
    private int pendingServerIndex;
    private string pendingServerBranch = "cn-official-official";
    private string? serverConvertFeedback;

    public MainWindow()
    {
        InitializeComponent();
        Title = "Fluent.RRA Air · v0.1.1";
        TitleBarBrandText.Text = "Fluent.RRA Air · v0.1.1";
        HomeBrandSubtitle.Text = LocalizationService.T("Fluent.RRA Air · 轻量启动与转服");
        Root.RequestedTheme = ElementTheme.Light;
        Root.ActualThemeChanged += OnActualThemeChanged;
        SystemBackdrop = new MicaBackdrop();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBarDragRegion);
        AppWindow.Resize(new SizeInt32(DefaultWindowWidth, DefaultWindowHeight));
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = true;
            presenter.IsMaximizable = false;
            presenter.PreferredMinimumWidth = MinimumWindowWidth;
            presenter.PreferredMinimumHeight = MinimumWindowHeight;
        }
        AppWindow.Changed += OnAppWindowChanged;

        MainNavigation.SelectedItem = HomeNavItem;
        LoadSettings();
        LocalizationService.SetLanguage(settings.Language);
        loading = true;
        LanguageCombo.ItemsSource = LanguageChoices;
        LanguageCombo.DisplayMemberPath = "Label";
        RefreshMaterialChoices();
        RefreshThemeChoices();
        RefreshChoiceLabels();
        ApplySettingsToControls();
        ApplyBackdropSetting(false);
        ApplyThemeSetting();
        LocalizationService.ApplyToTree(Root);
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            LocalizationService.ApplyToTree(Root);
            UpdateLocalizedDynamicTexts();
        });
        loading = false;
        UpdateLocalizedDynamicTexts();
        AppendLog("Fluent.RRA Air v0.1.1 已就绪。");
        if (!string.IsNullOrWhiteSpace(settings.GamePath))
        {
            AppendLog("已载入游戏路径：" + settings.GamePath);
            AppendCurrentChannelSummary(settings.GamePath);
        }
        Root.Loaded += OnRootLoaded;
        Closed += OnWindowClosed;
    }

    private void OnAppWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (!args.DidSizeChange || adjustingAspect) return;
        int width = Math.Max(MinimumWindowWidth, sender.Size.Width);
        int height = (int)Math.Round(width * 9.0 / 16.0);
        if (sender.Size.Width == width && sender.Size.Height == height) return;
        adjustingAspect = true;
        try
        {
            sender.Resize(new SizeInt32(width, height));
        }
        finally
        {
            adjustingAspect = false;
        }
    }

    private void LoadSettings()
    {
        try
        {
            if (File.Exists(LauncherSettings.FilePath))
            {
                var loaded = JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(LauncherSettings.FilePath));
                if (loaded is not null)
                {
                    settings.GamePath = loaded.GamePath ?? "";
                    settings.ServerIndex = loaded.ServerIndex;
                    settings.ServerBranch = loaded.ServerBranch ?? "";
                    settings.Language = loaded.Language ?? "zh-CN";
                    settings.BackdropMaterial = loaded.BackdropMaterial ?? "mica";
                    settings.AppearanceMode = loaded.AppearanceMode ?? "light";
                    settings.WindowMode = loaded.WindowMode;
                    settings.OverrideResolution = loaded.OverrideResolution;
                    settings.Width = loaded.Width;
                    settings.Height = loaded.Height;
                    settings.Normalize();
                }
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            AppendLog($"读取设置失败，使用默认值：{ex.Message}");
        }
    }

    private void SaveSettings()
    {
        try
        {
            settings.Normalize();
            var dir = Path.GetDirectoryName(LauncherSettings.FilePath)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(LauncherSettings.FilePath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppendLog($"保存设置失败：{ex.Message}");
        }
    }

    private static int ClampIndex(int index, int count) => Math.Clamp(index, 0, count - 1);

    private void ApplySettingsToControls()
    {
        loading = true;
        GamePathBox.Text = string.IsNullOrWhiteSpace(settings.GamePath)
            ? LocalizationService.T("尚未选择游戏路径") : settings.GamePath;
        ToolTipService.SetToolTip(BrowseButton, string.IsNullOrWhiteSpace(settings.GamePath)
            ? LocalizationService.T("选择 YuanShen.exe 或 GenshinImpact.exe")
            : LocalizationService.F("当前游戏路径：{0}", settings.GamePath));
        pendingServerIndex = ClampIndex(settings.ServerIndex, Servers.Length);
        pendingServerBranch = string.IsNullOrWhiteSpace(settings.ServerBranch)
            ? ServerChoices[pendingServerIndex].Id : settings.ServerBranch;
        if (pendingServerBranch == "cn-official-default") pendingServerBranch = "cn-official-official";
        int selectedServer = Array.FindIndex(ServerChoices, c => c.Id == pendingServerBranch);
        if (selectedServer < 0) selectedServer = Array.FindIndex(ServerChoices, c => c.Kind == pendingServerIndex);
        ServerCombo.SelectedIndex = Math.Max(0, selectedServer);
        WindowModeCombo.SelectedIndex = ClampIndex(settings.WindowMode, WindowModes.Length);
        ResolutionToggle.IsOn = settings.OverrideResolution;
        WidthNumber.Value = double.IsFinite(settings.Width) ? settings.Width : 1920;
        HeightNumber.Value = double.IsFinite(settings.Height) ? settings.Height : 1080;
        PresetCombo.SelectedIndex = MatchingPresetIndex();
        int languageIndex = Array.FindIndex(LanguageChoices, c => c.Code == settings.Language);
        LanguageCombo.SelectedIndex = Math.Max(0, languageIndex);
        loading = false;
        UpdateResolutionEnabled();
        UpdateArgumentPreview();
        UpdateServerConvertState();
    }

    private int MatchingPresetIndex()
    {
        for (int i = 0; i < Presets.Length - 1; i++)
        {
            if (Math.Abs(Presets[i].Width - settings.Width) < 0.5 && Math.Abs(Presets[i].Height - settings.Height) < 0.5)
                return i;
        }
        return Presets.Length - 1;
    }

    private void RefreshChoiceLabels()
    {
        int serverChoiceIndex = Array.FindIndex(ServerChoices, c => c.Id == pendingServerBranch && c.Enabled);
        if (serverChoiceIndex < 0) serverChoiceIndex = Array.FindIndex(ServerChoices, c => c.Kind == pendingServerIndex && c.Enabled);
        int selected = ServerCombo.SelectedIndex;
        int windowIndex = WindowModeCombo.SelectedIndex >= 0 ? WindowModeCombo.SelectedIndex : ClampIndex(settings.WindowMode, WindowModes.Length);
        int presetIndex = PresetCombo.SelectedIndex >= 0 ? PresetCombo.SelectedIndex : MatchingPresetIndex();
        bool wasLoading = loading;
        loading = true;
        ServerCombo.ItemsSource = ServerChoices.Select(c => c with { Label = LocalizationService.T(c.Label) }).ToList();
        ServerCombo.SelectedIndex = serverChoiceIndex >= 0 ? serverChoiceIndex : Math.Max(0, selected);
        WindowModeCombo.ItemsSource = WindowModes.Select(m => new Choice(LocalizationService.T(m.Label), m.Value)).ToList();
        WindowModeCombo.SelectedIndex = Math.Max(0, Math.Min(windowIndex, WindowModes.Length - 1));
        PresetCombo.ItemsSource = Presets.Select(p => p.Width == 0 ? LocalizationService.T("自定义") : p.Label).ToList();
        PresetCombo.SelectedIndex = Math.Max(0, Math.Min(presetIndex, Presets.Length - 1));
        loading = wasLoading;
        if (!wasLoading) UpdateServerConvertState();
    }

    private void CaptureDisplaySettings()
    {
        settings.WindowMode = ClampIndex(WindowModeCombo.SelectedIndex >= 0 ? WindowModeCombo.SelectedIndex : settings.WindowMode, WindowModes.Length);
        settings.OverrideResolution = ResolutionToggle.IsOn;
        if (double.IsFinite(WidthNumber.Value)) settings.Width = Math.Clamp(WidthNumber.Value, 320, 7680);
        if (double.IsFinite(HeightNumber.Value)) settings.Height = Math.Clamp(HeightNumber.Value, 180, 4320);
    }

    private void UpdateResolutionEnabled()
    {
        if (WindowModeCombo is null || ResolutionToggle is null || PresetCombo is null || WidthNumber is null || HeightNumber is null) return;
        bool enabled = launchInputsEnabled && !running && !startInProgress && !serverConvertBusy;
        WindowModeCombo.IsEnabled = enabled;
        ResolutionToggle.IsEnabled = enabled;
        PresetCombo.IsEnabled = enabled && ResolutionToggle.IsOn;
        WidthNumber.IsEnabled = enabled && ResolutionToggle.IsOn;
        HeightNumber.IsEnabled = enabled && ResolutionToggle.IsOn;
    }

    private void UpdateArgumentPreview()
    {
        if (LaunchArgumentText is null || WindowModeCombo is null || ResolutionToggle is null || WidthNumber is null || HeightNumber is null) return;
        var parts = new List<string>();
        switch (WindowModeCombo.SelectedIndex)
        {
            case 1: parts.Add("-screen-fullscreen 0"); break;
            case 2: parts.Add("-popupwindow"); parts.Add("-screen-fullscreen 0"); break;
            case 3: parts.Add("-screen-fullscreen 1"); break;
            case 4: parts.Add("-window-mode exclusive"); parts.Add("-screen-fullscreen 1"); break;
        }
        if (ResolutionToggle.IsOn && double.IsFinite(WidthNumber.Value) && double.IsFinite(HeightNumber.Value))
        {
            parts.Add($"-screen-width {(int)WidthNumber.Value}");
            parts.Add($"-screen-height {(int)HeightNumber.Value}");
        }
        LaunchArgumentText.Text = parts.Count == 0
            ? LocalizationService.T("启动参数：无（沿用游戏内窗口设置）")
            : LocalizationService.T("启动参数：") + string.Join(' ', parts) + LocalizationService.T("（仅下次启动生效）");
    }

    private void OnWindowModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (loading) return;
        CaptureDisplaySettings();
        SaveSettings();
        UpdateArgumentPreview();
    }

    private void OnToggleChanged(object sender, RoutedEventArgs e)
    {
        if (loading) return;
        CaptureDisplaySettings();
        UpdateResolutionEnabled();
        SaveSettings();
        UpdateArgumentPreview();
    }

    private void OnResolutionNumberChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (loading || updatingPreset) return;
        CaptureDisplaySettings();
        updatingPreset = true;
        PresetCombo.SelectedIndex = MatchingPresetIndex();
        updatingPreset = false;
        SaveSettings();
        UpdateArgumentPreview();
    }

    private void OnPresetChanged(object sender, SelectionChangedEventArgs e)
    {
        if (loading || updatingPreset) return;
        int index = PresetCombo.SelectedIndex;
        if (index >= 0 && index < Presets.Length - 1)
        {
            loading = true;
            WidthNumber.Value = Presets[index].Width;
            HeightNumber.Value = Presets[index].Height;
            loading = false;
        }
        CaptureDisplaySettings();
        SaveSettings();
        UpdateArgumentPreview();
    }

    private void RefreshMaterialChoices()
    {
        bool wasLoading = loading;
        loading = true;
        MaterialCombo.ItemsSource = new List<string> { LocalizationService.T("云母"), LocalizationService.T("云母 Alt"), LocalizationService.T("桌面亚克力") };
        MaterialCombo.SelectedIndex = Math.Max(0, Array.FindIndex(MaterialKeys, k => k == settings.BackdropMaterial));
        loading = wasLoading;
    }

    private void RefreshThemeChoices()
    {
        bool wasLoading = loading;
        loading = true;
        ThemeCombo.ItemsSource = new List<string> { LocalizationService.T("跟随系统"), LocalizationService.T("浅色"), LocalizationService.T("深色") };
        ThemeCombo.SelectedIndex = Math.Max(0, Array.FindIndex(ThemeKeys, k => k == settings.AppearanceMode));
        loading = wasLoading;
    }

    private void UpdateLocalizedDynamicTexts()
    {
        HostStatusText.Text = LocalizationService.T("Fluent.RRA Air · 启动与转服已就绪");
        if (!running && !startInProgress) StatusText.Text = LocalizationService.T("Fluent.RRA Air v0.1.1 · 空闲待命");
        if (string.IsNullOrWhiteSpace(settings.GamePath)) GamePathBox.Text = LocalizationService.T("尚未选择游戏路径");
        ToolTipService.SetToolTip(BrowseButton, string.IsNullOrWhiteSpace(settings.GamePath)
            ? LocalizationService.T("选择 YuanShen.exe 或 GenshinImpact.exe")
            : LocalizationService.F("当前游戏路径：{0}", settings.GamePath));
        UpdateArgumentPreview();
        UpdateServerConvertState();
    }

    private void OnServerChanged(object sender, SelectionChangedEventArgs e)
    {
        if (loading) return;
        if (ServerCombo.SelectedItem is ServerChoice selectedChoice)
        {
            pendingServerIndex = ClampIndex(selectedChoice.Kind, Servers.Length);
            pendingServerBranch = selectedChoice.Id;
            if (pendingServerBranch == "cn-official-default") pendingServerBranch = "cn-official-official";
        }
        serverConvertFeedback = null;
        UpdateServerConvertState();
    }

    private async Task RefreshServerProfileStatusAsync()
    {
        try
        {
            var status = await GameProfileInstaller.GetStatusAsync();
            serverProfileReady = status.Ready;
            serverProfileGlobalConversionAvailable = status.GlobalConversionAvailable;
            serverProfileGlobalConversionReason = string.IsNullOrWhiteSpace(status.GlobalConversionReason)
                ? "国际服客户端差异资料尚未发布" : status.GlobalConversionReason;
            serverProfileFeedback = $"清单 {status.Revision} · 运行库 {status.Version} · 约 {status.ArchiveBytes / 1048576.0:0} MiB · {status.State}";
        }
        catch (Exception ex)
        {
            serverProfileReady = false;
            serverProfileGlobalConversionAvailable = false;
            serverProfileGlobalConversionReason = ex.Message;
            serverProfileFeedback = "转换资料不可用：" + ex.Message;
        }
        UpdateServerConvertState();
    }

    private void UpdateServerConvertState()
    {
        if (ServerCombo is null || ServerConvertButton is null || ServerHintText is null || CurrentServerText is null) return;
        bool canInteract = launchInputsEnabled && !running && !startInProgress && !serverConvertBusy;
        ServerCombo.IsEnabled = canInteract;
        var pendingChoice = ServerChoices.FirstOrDefault(c => c.Id == pendingServerBranch);
        bool targetAvailable = pendingServerIndex != 3 && (pendingChoice?.Enabled ?? false) ||
            pendingServerIndex == 3 && serverProfileGlobalConversionAvailable && (pendingChoice?.Enabled ?? false);
        ServerConvertButton.IsEnabled = canInteract && pendingServerIndex != settings.ServerIndex && targetAvailable;
        if (serverConvertBusy)
            ServerHintText.Text = LocalizationService.T("正在转换服务器，请稍候…");
        else if (!string.IsNullOrWhiteSpace(serverConvertFeedback))
            ServerHintText.Text = serverConvertFeedback;
        else if (pendingServerIndex == 3 && !serverProfileGlobalConversionAvailable)
            ServerHintText.Text = LocalizationService.F("国际服转换尚未开放：{0}", serverProfileGlobalConversionReason);
        else if (pendingServerIndex != settings.ServerIndex)
            ServerHintText.Text = LocalizationService.F("待转换：{0} → 当前生效：{1} · 点击“转换”生效",
                LocalizationService.T(Servers[pendingServerIndex].Label), LocalizationService.T(Servers[settings.ServerIndex].Label));
        else
            ServerHintText.Text = LocalizationService.T("切换服务器（官服 / B服 / 国际服）");
        CurrentServerText.Text = LocalizationService.F("当前生效：{0}", LocalizationService.T(Servers[settings.ServerIndex].Label));
        if (ServerProfileStatusText is not null)
            ServerProfileStatusText.Text = serverProfileFeedback ?? LocalizationService.T("正在检查转换资料…");
    }

    private async void OnConvertServerClick(object sender, RoutedEventArgs e)
    {
        if (serverConvertBusy || running || startInProgress) return;
        int target = pendingServerIndex;
        int active = settings.ServerIndex;
        if (target == active)
        {
            UpdateServerConvertState();
            return;
        }
        if (target == 0)
        {
            // Automatic is a policy choice, not a config rewrite: leave config.ini untouched from now on.
            settings.ServerIndex = 0;
            settings.ServerBranch = "auto";
            SaveSettings();
            serverConvertFeedback = null;
            AppendLog("[服务器] 已切换为自动模式：后续启动保持 config.ini 渠道不变。");
            UpdateServerConvertState();
            return;
        }
        if (target == 3 && !serverProfileGlobalConversionAvailable)
        {
            serverConvertFeedback = "未执行：" + serverProfileGlobalConversionReason;
            AppendLog("[服务器] " + serverConvertFeedback);
            UpdateServerConvertState();
            return;
        }
        string? directory = Path.GetDirectoryName(settings.GamePath);
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            serverConvertFeedback = "转换失败：请先选择有效的游戏路径。";
            AppendLog("[服务器] " + serverConvertFeedback);
            UpdateServerConvertState();
            return;
        }
        string expectedExe = target == 3 ? "GenshinImpact.exe" : "YuanShen.exe";
        bool hasCn = File.Exists(Path.Combine(directory, "YuanShen.exe")) && Directory.Exists(Path.Combine(directory, "YuanShen_Data"));
        bool hasGlobal = File.Exists(Path.Combine(directory, "GenshinImpact.exe")) && Directory.Exists(Path.Combine(directory, "GenshinImpact_Data"));
        string? direction = null;
        if (target == 3)
        {
            if (hasCn) direction = "cn-to-os";
            else if (!hasGlobal)
            {
                serverConvertFeedback = "转换失败：未找到可用的国服或国际服客户端目录。";
                AppendLog("[服务器] " + serverConvertFeedback);
                UpdateServerConvertState();
                return;
            }
        }
        else
        {
            if (hasGlobal) direction = "os-to-cn";
            else if (!hasCn)
            {
                serverConvertFeedback = "转换失败：未找到可用的国服或国际服客户端目录。";
                AppendLog("[服务器] " + serverConvertFeedback);
                UpdateServerConvertState();
                return;
            }
        }

        string targetLabel = target switch
        {
            1 => "官方服 | Official | Official",
            2 => "渠道服 | Bili | Default",
            _ => "国际服 | Official | Default",
        };
        serverConvertBusy = true;
        serverConvertFeedback = null;
        conversionCancellation = new CancellationTokenSource();
        SetLaunchInputsEnabled(false);
        UpdateServerConvertState();
        StartButton.IsEnabled = false;
        HostIpcClient? client = null;
        GameProfileInstaller.Change? pluginChange = null;
        ContentDialog? progressDialog = null;
        Task? progressShowing = null;
        try
        {
            if (direction is not null)
            {
                bool toGlobal = direction == "cn-to-os";
                AppendLog(toGlobal
                    ? "[服务器] 开始官方 Sophon CN→Global 客户端差异转换：按本地与官方同版本动态生成差异计划。"
                    : "[服务器] 检测到国际服客户端，先执行官方 Sophon Global→CN 反向差异转换。");
                await RunGlobalConversionWithProgressAsync(directory, direction);
                AppendLog(toGlobal
                    ? "[服务器] CN→Global 客户端转换完成，继续写入国际服渠道配置。"
                    : "[服务器] Global→CN 反向转换完成，继续应用到 " + Servers[target].Label + "。");
            }

            string executable = Path.Combine(directory, expectedExe);
            if (!File.Exists(executable))
                throw new FileNotFoundException("未找到目标客户端 " + expectedExe + "。", executable);

            var stageText = new TextBlock
            {
                Text = target == 2
                    ? (serverProfileReady ? "正在安装并校验官方 B 服 SDK…" : "首次使用：正在下载约 162 MB 官方 B 服 SDK，解压并校验完整性…")
                    : target == 1 ? "正在停用 B 服运行库并准备官服配置…" : "正在写入并校验国际服渠道配置…",
                TextWrapping = TextWrapping.Wrap, FontSize = 13,
            };
            var stageDetail = new TextBlock
            {
                Text = target == 2 ? "将写入 PCGameSDK.dll + BLPlatform64；请保持网络连接，勿关闭应用。"
                    : target == 1 ? "目标配置：channel=1 / sub_channel=1 / cps=mihoyo"
                    : "目标配置：channel=1 / sub_channel=0 / cps=mihoyo",
                Opacity = 0.72, FontSize = 12, TextWrapping = TextWrapping.Wrap,
            };
            var stagePanel = new StackPanel { Spacing = 12, MinWidth = 430 };
            stagePanel.Children.Add(stageText);
            stagePanel.Children.Add(new ProgressBar { IsIndeterminate = true, Height = 8 });
            stagePanel.Children.Add(stageDetail);
            progressDialog = new ContentDialog
            {
                XamlRoot = Root.XamlRoot, RequestedTheme = Root.ActualTheme,
                Title = "正在转换服务器", Content = stagePanel,
                PrimaryButtonText = "转换进行中，请勿关闭…", IsPrimaryButtonEnabled = false,
                DefaultButton = ContentDialogButton.None,
            };
            progressShowing = progressDialog.ShowAsync().AsTask();
            await Task.Delay(180);

            AppendLog($"[服务器] 开始转换：目标={Servers[target].Label}，目标客户端={executable}；仅在验证成功后提交渠道配置。");
            client = new HostIpcClient();
            client.HostEvent += OnHostEvent;
            await client.StartHelperAsync();
            pluginChange = await GameProfileInstaller.PrepareAsync(target, directory);
            stageText.Text = "正在写入并回读校验渠道配置…";
            var response = await client.SendAsync("convert-server", new { gamePath = executable, serverKind = target }, 15000);
            int result = response.GetProperty("result").GetInt32();
            if (result != 0)
            {
                string reason = result switch
                {
                    2 => "Host 正忙（游戏会话仍在运行）",
                    3 => "目标客户端可执行文件不存在",
                    4 => "所选渠道与目标客户端可执行文件不匹配",
                    5 => "config.ini 读取、备份或写入失败",
                    _ => $"Host 返回错误 {result}",
                };
                throw new InvalidOperationException(reason);
            }
            GameProfileInstaller.Commit(pluginChange);
            pluginChange = null;
            settings.ServerIndex = target;
            settings.ServerBranch = pendingServerBranch;
            settings.GamePath = executable;
            GamePathBox.Text = executable;
            ToolTipService.SetToolTip(BrowseButton, LocalizationService.F("当前游戏路径：{0}", executable));
            SaveSettings();
            serverConvertFeedback = $"转换已完成：{targetLabel}。";
            AppendLog($"[服务器] 转换成功并已生效：{Servers[target].Label}；config.ini 已校验并更新，当前客户端：{executable}。");
            if (progressDialog is not null)
            {
                progressDialog.Hide();
                progressDialog = null;
            }
            if (progressShowing is not null)
            {
                await progressShowing;
                progressShowing = null;
            }
            string doneText = target switch
            {
                2 => "已切换到渠道服 | Bili | Default。\n\nconfig.ini：channel=14 / sub_channel=0 / cps=bilibili\n官方 PCGameSDK.dll + BLPlatform64 已安装并校验。\n\n现在可以返回主页启动游戏。",
                1 => "已切换到官方服 | Official | Official。\n\nconfig.ini：channel=1 / sub_channel=1 / cps=mihoyo\nB 服运行库已停用。\n\n现在可以返回主页启动游戏。",
                _ => "已切换到国际服 | Official | Default。\n\nconfig.ini：channel=1 / sub_channel=0 / cps=mihoyo\n入口：GenshinImpact.exe\n\n现在可以返回主页启动游戏；旧国服文件保留在本地转换备份中。",
            };
            await new ContentDialog
            {
                XamlRoot = Root.XamlRoot, RequestedTheme = Root.ActualTheme,
                Title = "转换已完成",
                Content = new TextBlock { Text = doneText, TextWrapping = TextWrapping.Wrap, MaxWidth = 480 },
                CloseButtonText = "知道了", DefaultButton = ContentDialogButton.Close,
            }.ShowAsync();
        }
        catch (OperationCanceledException)
        {
            serverConvertFeedback = "转换已取消。";
            AppendLog("[服务器] 转换已取消。");
            if (progressDialog is not null)
            {
                try { progressDialog.Hide(); } catch { }
                progressDialog = null;
            }
            if (progressShowing is not null)
            {
                try { await progressShowing; } catch { }
                progressShowing = null;
            }
        }
        catch (Exception ex)
        {
            GameProfileInstaller.Rollback(pluginChange);
            pluginChange = null;
            serverConvertFeedback = $"转换失败：{ex.Message} · 当前生效仍为 {Servers[settings.ServerIndex].Label}";
            AppendLog("[服务器] 转换失败：" + ex.Message);
            if (progressDialog is not null)
            {
                try { progressDialog.Hide(); } catch { }
                progressDialog = null;
            }
            if (progressShowing is not null)
            {
                try { await progressShowing; } catch { }
                progressShowing = null;
            }
            if (!windowClosed)
            {
                try
                {
                    await new ContentDialog
                    {
                        XamlRoot = Root.XamlRoot, RequestedTheme = Root.ActualTheme,
                        Title = "转换失败",
                        Content = new TextBlock
                        {
                            Text = ex.Message + "\n\n当前生效仍为：" + Servers[settings.ServerIndex].Label + "\n未完成的变更已回滚。",
                            TextWrapping = TextWrapping.Wrap, MaxWidth = 480,
                        },
                        CloseButtonText = "知道了", DefaultButton = ContentDialogButton.Close,
                    }.ShowAsync();
                }
                catch (Exception dialogError)
                {
                    AppendLog("[服务器] 显示失败提示时出错：" + dialogError.Message);
                }
            }
        }
        finally
        {
            if (progressDialog is not null)
            {
                try { progressDialog.Hide(); } catch { }
                progressDialog = null;
                if (progressShowing is not null)
                {
                    try { await progressShowing; } catch { }
                    progressShowing = null;
                }
            }
            if (client is not null)
            {
                client.HostEvent -= OnHostEvent;
                try { await client.ShutdownAsync(); }
                catch (Exception cleanupError) { AppendLog("[服务器] 关闭转换 Helper 时忽略：" + cleanupError.Message); }
            }
            conversionCancellation?.Dispose();
            conversionCancellation = null;
            serverConvertBusy = false;
            SetLaunchInputsEnabled(!running);
            StartButton.IsEnabled = !running && !startInProgress;
            UpdateServerConvertState();
        }
    }

    private async Task RunGlobalConversionWithProgressAsync(string gameDirectory, string direction)
    {
        var status = new TextBlock { Text = "正在校验官方区服清单与差异计划…", TextWrapping = TextWrapping.Wrap, FontSize = 13 };
        bool toGlobal = direction == "cn-to-os";
        var detail = new TextBlock { Text = (toGlobal ? "CN → Global" : "Global → CN") + " · 官方 Sophon 动态版本差异块", Opacity = 0.72, FontSize = 12 };
        var bar = new ProgressBar { Minimum = 0, Maximum = 100, Value = 3, Height = 8, IsIndeterminate = false };
        var panel = new StackPanel { Spacing = 12, MinWidth = 440 };
        panel.Children.Add(status); panel.Children.Add(bar); panel.Children.Add(detail);
        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot, RequestedTheme = Root.ActualTheme,
            Title = toGlobal ? "正在转换国际服客户端" : "正在恢复国服客户端", Content = panel,
            PrimaryButtonText = "转换进行中，请勿关闭…", IsPrimaryButtonEnabled = false,
            DefaultButton = ContentDialogButton.None,
        };
        int verified = 0;
        void ApplyProgress(string line)
        {
            line = line.Trim();
            if (line.StartsWith("Official client manifests:", StringComparison.Ordinal))
            {
                status.Text = "官方清单校验通过，正在下载并校验差异块…"; bar.Value = 8;
                detail.Text = line;
            }
            else if (line.StartsWith("chunks ", StringComparison.Ordinal) && line.Contains('/'))
            {
                string[] p = line[7..].Split('/');
                if (p.Length == 2 && int.TryParse(p[0], out int n) && int.TryParse(p[1], out int total) && total > 0)
                {
                    bar.Value = 8 + 72.0 * n / total;
                    status.Text = $"正在下载、解压并校验官方差异块：{n} / {total}";
                    detail.Text = "每个块校验 XxHash64 与解压 MD5；已校验块会缓存，网络中断可断点复用。";
                }
            }
            else if (line.StartsWith("verified ", StringComparison.Ordinal))
            {
                verified++;
                bar.Value = 80 + 19.0 * Math.Min(verified, 58) / 58;
                status.Text = $"正在隔离目录重建并校验目标文件：{verified} 个";
                detail.Text = line[9..];
            }
            else if (line.StartsWith("Dry-run complete:", StringComparison.Ordinal))
            {
                bar.Value = 96; status.Text = "全部目标文件校验通过，正在提交转换…";
            }
            else if (line.StartsWith("Committed ", StringComparison.Ordinal))
            {
                bar.Value = 100; status.Text = "转换已提交，正在确认配置与渠道标记…";
            }
        }
        Task showing = dialog.ShowAsync().AsTask();
        await Task.Delay(180);
        try
        {
            await MetaServiceClient.ConvertClientAsync(Path.Combine(gameDirectory, toGlobal ? "YuanShen.exe" : "GenshinImpact.exe"), direction,
                line => DispatcherQueue.TryEnqueue(() => ApplyProgress(line)), conversionCancellation?.Token ?? CancellationToken.None);
        }
        finally
        {
            dialog.Hide();
            await showing;
        }
    }

    private static bool IsGameExecutablePath(string? path) =>
        !string.IsNullOrWhiteSpace(path) && File.Exists(path) &&
        (Path.GetFileName(path).Equals("YuanShen.exe", StringComparison.OrdinalIgnoreCase) ||
         Path.GetFileName(path).Equals("GenshinImpact.exe", StringComparison.OrdinalIgnoreCase));

    private static (string Channel, string SubChannel, string Cps) ReadConfigChannel(string gameExecutablePath)
    {
        string channel = "", subChannel = "", cps = "";
        try
        {
            string? directory = Path.GetDirectoryName(gameExecutablePath);
            string config = Path.Combine(directory ?? "", "config.ini");
            if (string.IsNullOrWhiteSpace(directory) || !File.Exists(config)) return (channel, subChannel, cps);
            bool inGeneral = false;
            foreach (string line in File.ReadLines(config))
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith('[') && trimmed.EndsWith(']'))
                {
                    inGeneral = trimmed.Equals("[General]", StringComparison.OrdinalIgnoreCase);
                    continue;
                }
                if (!inGeneral) continue;
                int equals = trimmed.IndexOf('=');
                if (equals <= 0) continue;
                string key = trimmed[..equals].Trim();
                string value = trimmed[(equals + 1)..].Trim();
                if (key.Equals("channel", StringComparison.OrdinalIgnoreCase)) channel = value;
                else if (key.Equals("sub_channel", StringComparison.OrdinalIgnoreCase)) subChannel = value;
                else if (key.Equals("cps", StringComparison.OrdinalIgnoreCase)) cps = value;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return (channel, subChannel, cps);
    }

    private void AppendCurrentChannelSummary(string gameExecutablePath)
    {
        if (!File.Exists(gameExecutablePath)) return;
        string exeName = Path.GetFileName(gameExecutablePath);
        var (channel, subChannel, cps) = ReadConfigChannel(gameExecutablePath);
        if (string.IsNullOrEmpty(channel) && string.IsNullOrEmpty(subChannel) && string.IsNullOrEmpty(cps))
            AppendLog($"[配置] 当前入口 {exeName}；未读取到 config.ini 的 [General] channel/sub_channel/cps。");
        else
            AppendLog($"[配置] 当前入口 {exeName}；config.ini channel={channel} / sub_channel={subChannel} / cps={cps}。");
    }

    private static int DetectServerKind(string gameExecutablePath)
    {
        string exeName = Path.GetFileName(gameExecutablePath);
        if (exeName.Equals("GenshinImpact.exe", StringComparison.OrdinalIgnoreCase)) return 3;
        if (exeName.Equals("YuanShen.exe", StringComparison.OrdinalIgnoreCase))
        {
            var (channel, _, cps) = ReadConfigChannel(gameExecutablePath);
            if (channel == "14" || cps.Equals("bilibili", StringComparison.OrdinalIgnoreCase)) return 2;
        }
        return 1;
    }

    private async void OnBrowseClick(object sender, RoutedEventArgs e)
    {
        if (running || startInProgress || serverConvertBusy) return;
        try
        {
            var picker = new FileOpenPicker();
            picker.FileTypeFilter.Add(".exe");
            var hwnd = WindowNative.GetWindowHandle(this);
            InitializeWithWindow.Initialize(picker, hwnd);
            var file = await picker.PickSingleFileAsync();
            if (file is null) return;
            if (!IsGameExecutablePath(file.Path))
            {
                AppendLog("[路径] 请选择 YuanShen.exe 或 GenshinImpact.exe。");
                return;
            }
            settings.GamePath = file.Path;
            GamePathBox.Text = file.Path;
            ToolTipService.SetToolTip(BrowseButton, LocalizationService.F("当前游戏路径：{0}", file.Path));
            int detected = DetectServerKind(file.Path);
            settings.ServerIndex = detected;
            settings.ServerBranch = ServerChoices[detected].Id;
            pendingServerIndex = detected;
            pendingServerBranch = settings.ServerBranch;
            loading = true;
            ServerCombo.SelectedIndex = detected;
            loading = false;
            SaveSettings();
            serverConvertFeedback = null;
            AppendLog($"已选择游戏路径：{file.Path}");
            AppendCurrentChannelSummary(file.Path);
            UpdateServerConvertState();
        }
        catch (Exception ex)
        {
            AppendLog($"路径选择不可用：{ex.Message}");
        }
    }

    private async void OnStartClick(object sender, RoutedEventArgs e)
    {
        if (running || startInProgress) return;
        if (!IsGameExecutablePath(settings.GamePath))
        {
            AppendLog("[启动] 请先选择有效的游戏路径（YuanShen.exe 或 GenshinImpact.exe）。");
            StatusText.Text = LocalizationService.T("请先选择有效的游戏路径。");
            return;
        }
        startInProgress = true;
        StartButton.IsEnabled = false;
        HostIpcClient? client = null;
        try
        {
            client = new HostIpcClient();
            ipc = client;
            client.HostEvent += OnHostEvent;
            StatusText.Text = LocalizationService.T("状态：正在请求管理员 Air Helper…");
            await client.StartHelperAsync();
            AppendLog($"[Helper] 已连接，PID={client.HelperProcessId}");
            StatusText.Text = LocalizationService.T("状态：正在通过 Helper 启动游戏…");
            var response = await client.SendAsync("start", new
            {
                gamePath = settings.GamePath,
                serverKind = settings.ServerIndex,
                windowMode = settings.WindowMode,
                width = (int)settings.Width,
                height = (int)settings.Height,
                overrideResolution = settings.OverrideResolution,
            }, 60000);
            int result = response.GetProperty("result").GetInt32();
            if (result != 0)
            {
                AppendLog($"[Host] Start 返回 {result}；游戏未启动。");
                var failedStartClient = ipc;
                ipc = null;
                if (failedStartClient is not null)
                {
                    failedStartClient.HostEvent -= OnHostEvent;
                    try { await failedStartClient.ShutdownAsync(); } catch { }
                }
                StatusText.Text = LocalizationService.F("状态：启动失败 ({0})", result);
                startInProgress = false;
                StartButton.IsEnabled = true;
                return;
            }
            running = true;
            startInProgress = false;
            StartButton.IsEnabled = false;
            StopButton.IsEnabled = true;
            SetLaunchInputsEnabled(false);
            StatusText.Text = LocalizationService.T("状态：游戏运行中");
            AppendLog($"[Host] 游戏已启动（{Servers[settings.ServerIndex].Label}）。");
            StartPolling();
        }
        catch (Exception ex)
        {
            AppendLog($"[启动] Helper 未连接或启动失败：{ex.GetType().Name}: {ex.Message}");
            StatusText.Text = LocalizationService.T("状态：启动失败，请查看日志");
            var failedClient = ipc;
            ipc = null;
            if (failedClient is not null)
            {
                failedClient.HostEvent -= OnHostEvent;
                try { await failedClient.ShutdownAsync(); } catch { }
            }
            startInProgress = false;
            running = false;
            StartButton.IsEnabled = true;
            StopButton.IsEnabled = false;
            SetLaunchInputsEnabled(true);
        }
    }

    private void SetLaunchInputsEnabled(bool enabled)
    {
        launchInputsEnabled = enabled;
        BrowseButton.IsEnabled = enabled;
        ServerCombo.IsEnabled = enabled && !serverConvertBusy;
        ServerConvertButton.IsEnabled = false;
        LanguageCombo.IsEnabled = enabled;
        ThemeCombo.IsEnabled = enabled;
        MaterialCombo.IsEnabled = enabled;
        VersionNotesButton.IsEnabled = enabled;
        UpdateResolutionEnabled();
        if (enabled) UpdateServerConvertState();
    }

    private void StartPolling()
    {
        pollTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        pollTimer.Tick -= OnPollTick;
        pollTimer.Tick += OnPollTick;
        pollTimer.Start();
    }

    private async void OnPollTick(object? sender, object e)
    {
        if (!running || pollBusy || ipc is null) return;
        pollBusy = true;
        try
        {
            var response = await ipc.SendAsync("poll", new { }, 5000);
            if (response.GetProperty("result").GetInt32() == 0)
            {
                var data = response.GetProperty("data");
                bool alive = data.GetProperty("processAlive").GetUInt32() != 0;
                uint pid = data.GetProperty("processId").GetUInt32();
                if (!alive)
                {
                    AppendLog($"[Host] 检测到游戏进程 PID={pid} 已退出。");
                    await EndRunAsync(false, "");
                    return;
                }
                string pollStatus = LocalizationService.T("状态：游戏运行中") + $" · Helper PID {ipc.HelperProcessId} · Game PID {pid}";
                if (!string.Equals(StatusText.Text, pollStatus, StringComparison.Ordinal))
                    StatusText.Text = pollStatus;
            }
        }
        catch (Exception ex)
        {
            AppendLog($"[IPC] 轮询失败：{ex.GetType().Name}: {ex.Message}");
            await EndRunAsync(false, "");
        }
        finally { pollBusy = false; }
    }

    private async Task EndRunAsync(bool terminate, string reason)
    {
        if (!running) return;
        pollTimer?.Stop();
        running = false;
        try
        {
            if (ipc?.IsConnected == true)
                await ipc.SendAsync("stop", new { terminate, reason }, 10000);
        }
        catch (Exception ex)
        {
            AppendLog($"[IPC] stop 失败：{ex.GetType().Name}: {ex.Message}");
        }
        var idleClient = ipc;
        ipc = null;
        if (idleClient is not null)
        {
            idleClient.HostEvent -= OnHostEvent;
            try
            {
                await idleClient.ShutdownAsync();
                AppendLog("[Helper] 游戏会话结束，Helper 已退出。");
            }
            catch (Exception ex)
            {
                AppendLog("[Helper] 关闭时出现可忽略清理错误：" + ex.Message);
            }
        }
        StartButton.IsEnabled = true;
        StopButton.IsEnabled = false;
        SetLaunchInputsEnabled(true);
        StatusText.Text = LocalizationService.T("状态：已停止，可重新启动");
        AppendLog("[会话] 已停止。");
    }

    private async void OnStopClick(object sender, RoutedEventArgs e)
    {
        await EndRunAsync(true, "用户请求结束游戏");
    }

    private void OnHostEvent(uint kind, string text)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            if (windowClosed) return;
            if (kind == 1 && !string.IsNullOrEmpty(text)) AppendLog(text);
            else if (kind == 2 && !string.IsNullOrEmpty(text)) StatusText.Text = text;
        });
    }

    private async void OnWindowClosed(object sender, WindowEventArgs args)
    {
        windowClosed = true;
        conversionCancellation?.Cancel();
        if (pollTimer is not null)
        {
            pollTimer.Stop();
            pollTimer.Tick -= OnPollTick;
            pollTimer = null;
        }
        Root.ActualThemeChanged -= OnActualThemeChanged;
        AppWindow.Changed -= OnAppWindowChanged;
        Root.Loaded -= OnRootLoaded;
        Closed -= OnWindowClosed;
        running = false;
        var client = ipc;
        ipc = null;
        if (client is not null)
        {
            client.HostEvent -= OnHostEvent;
            await client.ShutdownAsync();
        }
        conversionCancellation?.Dispose();
        conversionCancellation = null;
        logBuffer.Clear();
        logFlushScheduled = false;
    }

    private async void OnNavigationSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (HomePage is null || GameParametersPage is null || SettingsPage is null) return;
        bool home = ReferenceEquals(sender.SelectedItem, HomeNavItem);
        bool settingsSelected = ReferenceEquals(sender.SelectedItem, SettingsNavItem);
        HomePage.Visibility = home ? Visibility.Visible : Visibility.Collapsed;
        GameParametersPage.Visibility = !home && !settingsSelected ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = settingsSelected ? Visibility.Visible : Visibility.Collapsed;
        LocalizationService.ApplyToTree(Root);
        UpdateLocalizedDynamicTexts();
        await Task.Delay(120);
        LocalizationService.ApplyToTree(Root);
        UpdateLocalizedDynamicTexts();
        if (!home && !settingsSelected) _ = RefreshServerProfileStatusAsync();
    }

    private async void OnRootLoaded(object sender, RoutedEventArgs e)
    {
        await Task.Delay(100);
        LocalizationService.ApplyToTree(Root);
        UpdateLocalizedDynamicTexts();
        _ = RefreshServerProfileStatusAsync();
    }

    private void AppendLog(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (DispatcherQueue.HasThreadAccess) AppendLogCore(text);
        else DispatcherQueue.TryEnqueue(() => AppendLogCore(text));
    }

    private void AppendLogCore(string text)
    {
        logBuffer.Append('[').Append(DateTime.Now.ToString("HH:mm:ss")).Append("] ").AppendLine(text);
        if (logBuffer.Length > MaxLogCharacters)
            logBuffer.Remove(0, logBuffer.Length - MaxLogCharacters);
        if (logFlushScheduled) return;
        logFlushScheduled = true;
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, FlushLog);
    }

    private void FlushLog()
    {
        logFlushScheduled = false;
        if (windowClosed) return;
        LogBox.Text = logBuffer.ToString();
        LogBox.SelectionStart = LogBox.Text.Length;
    }

    private static Color ParseColor(string hex)
    {
        string digits = hex.TrimStart('#');
        if (digits.Length == 6) digits = "FF" + digits;
        uint value = Convert.ToUInt32(digits, 16);
        return Color.FromArgb((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);
    }

    private void ApplyThemePalette(bool light)
    {
        foreach (var pair in ThemePalette)
        {
            if (Application.Current.Resources[pair.Key] is SolidColorBrush brush)
                brush.Color = ParseColor(light ? pair.Value.Light : pair.Value.Dark);
        }
        if (Application.Current.Resources["AppBackdropBrush"] is LinearGradientBrush backdrop)
        {
            string[] stops = light ? LightBackdrop : DarkBackdrop;
            for (int i = 0; i < backdrop.GradientStops.Count && i < stops.Length; i++)
                backdrop.GradientStops[i].Color = ParseColor(stops[i]);
        }
        SakuraBackdrop.Opacity = light ? 1 : 0;
        StarryBackdrop.Opacity = light ? 0 : 1;
    }

    private void ApplyTitleBarColors(bool light)
    {
        try
        {
            var titleBar = AppWindow.TitleBar;
            Color clear = Color.FromArgb(0, 0, 0, 0);
            Color foreground = light ? Color.FromArgb(255, 45, 27, 51) : Color.FromArgb(255, 247, 244, 255);
            Color inactive = light ? Color.FromArgb(155, 45, 27, 51) : Color.FromArgb(165, 247, 244, 255);
            Color hover = light ? Color.FromArgb(255, 241, 196, 216) : Color.FromArgb(61, 199, 194, 255);
            Color pressed = light ? Color.FromArgb(255, 176, 80, 115) : Color.FromArgb(255, 169, 155, 255);
            titleBar.ButtonBackgroundColor = clear;
            titleBar.ButtonInactiveBackgroundColor = clear;
            titleBar.ButtonForegroundColor = foreground;
            titleBar.ButtonInactiveForegroundColor = inactive;
            titleBar.ButtonHoverBackgroundColor = hover;
            titleBar.ButtonHoverForegroundColor = foreground;
            titleBar.ButtonPressedBackgroundColor = pressed;
            titleBar.ButtonPressedForegroundColor = light ? Color.FromArgb(255, 255, 255, 255) : Color.FromArgb(255, 18, 21, 45);
        }
        catch (Exception ex)
        {
            AppendLog("[标题栏] 无法自定义窗口按钮颜色：" + ex.Message);
        }
    }

    private void ApplyThemeSetting()
    {
        Root.RequestedTheme = settings.AppearanceMode switch
        {
            "light" => ElementTheme.Light,
            "system" => ElementTheme.Default,
            _ => ElementTheme.Dark,
        };
        bool light = settings.AppearanceMode == "light" || (settings.AppearanceMode == "system" && Root.ActualTheme == ElementTheme.Light);
        ApplyThemePalette(light);
        ApplyTitleBarColors(light);
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        bool light = Root.ActualTheme == ElementTheme.Light;
        ApplyThemePalette(light);
        ApplyTitleBarColors(light);
    }

    private void OnThemeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (loading || ThemeCombo.SelectedIndex < 0) return;
        settings.AppearanceMode = ThemeKeys[ThemeCombo.SelectedIndex];
        SaveSettings();
        ApplyThemeSetting();
    }

    private void ApplyBackdropSetting(bool reportError)
    {
        try
        {
            SystemBackdrop = settings.BackdropMaterial switch
            {
                "micaAlt" => new MicaBackdrop { Kind = Microsoft.UI.Composition.SystemBackdrops.MicaKind.BaseAlt },
                "acrylic" => new DesktopAcrylicBackdrop(),
                _ => new MicaBackdrop(),
            };
            if (reportError) MaterialStatusText.Text = "";
        }
        catch (Exception ex)
        {
            settings.BackdropMaterial = "mica";
            SystemBackdrop = new MicaBackdrop();
            if (reportError)
            {
                MaterialStatusText.Text = "当前设备无法使用所选背景材质，已恢复默认材质。";
                AppendLog("[材质] " + ex.Message);
            }
        }
    }

    private async void OnLanguageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (loading || LanguageCombo.SelectedIndex < 0) return;
        settings.Language = LanguageChoices[LanguageCombo.SelectedIndex].Code;
        SaveSettings();
        LocalizationService.SetLanguage(settings.Language);
        serverConvertFeedback = null;
        serverProfileFeedback = null;
        RefreshMaterialChoices();
        RefreshThemeChoices();
        RefreshChoiceLabels();
        ApplyThemeSetting();
        LocalizationService.ApplyToTree(Root);
        UpdateLocalizedDynamicTexts();
        await Task.Delay(120);
        LocalizationService.ApplyToTree(Root);
        UpdateLocalizedDynamicTexts();
        _ = RefreshServerProfileStatusAsync();
    }

    private void OnMaterialChanged(object sender, SelectionChangedEventArgs e)
    {
        if (loading || MaterialCombo.SelectedIndex < 0) return;
        settings.BackdropMaterial = MaterialKeys[MaterialCombo.SelectedIndex];
        SaveSettings();
        ApplyBackdropSetting(true);
    }

    private async void OnVersionNotesClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var notes = new TextBlock
            {
                Text = LocalizationService.ReleaseNotes(settings.Language),
                TextWrapping = TextWrapping.Wrap,
                FontFamily = (FontFamily)Application.Current.Resources["AppMediumFont"],
                FontSize = 14,
                LineHeight = 23,
            };
            var scroll = new ScrollViewer { Content = notes, MaxHeight = 560, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var dialog = new ContentDialog
            {
                XamlRoot = Root.XamlRoot,
                RequestedTheme = Root.ActualTheme,
                Title = LocalizationService.T("版本说明"),
                Content = scroll,
                CloseButtonText = LocalizationService.T("关闭对话框"),
                DefaultButton = ContentDialogButton.Close,
            };
            await dialog.ShowAsync();
        }
        catch (Exception ex)
        {
            AppendLog("[版本说明] " + ex.Message);
        }
    }
}
