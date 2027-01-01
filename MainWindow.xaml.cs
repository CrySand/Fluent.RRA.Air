using Fluent.RRA.Air.Core.Application;
using Fluent.RRA.Air.Core.Models;
using Fluent.RRA.Air.Core.Modules.ServerConversion;
using Fluent.RRA.Air.Core.Settings;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.Storage.Pickers;
using Windows.UI;
using WinRT.Interop;

namespace Fluent.RRA.Air;

public sealed partial class MainWindow : Window
{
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
    private static readonly ServerChoice[] ServerChoices = ServerCatalog.Options
        .Select(o => new ServerChoice(o.ChoiceLabelKey, (int)o.Kind, o.Id, o.Enabled, o.Reason))
        .ToArray();
    private static readonly Choice[] Servers = ServerCatalog.Options
        .Select(o => new Choice(o.DisplayLabelKey, (int)o.Kind))
        .ToArray();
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

    private readonly AirApplication app = new();
    private LauncherSettings settings => app.Settings;
    private CancellationTokenSource? conversionCancellation;
    private bool loading = true;
    private bool updatingPreset;
    private bool logFlushScheduled;
    private bool startInProgress;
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
    private GameVersionReport? lastVersionReport;

    public MainWindow()
    {
        InitializeComponent();
        Title = $"Fluent.RRA Air · v{AirVersion.Current}";
        TitleBarBrandText.Text = Title;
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

        app.Log.Changed += OnLogChanged;
        app.Launch.SessionEnded += OnLaunchSessionEnded;

        MainNavigation.SelectedItem = HomeNavItem;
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
        app.Log.Append($"Fluent.RRA Air v{AirVersion.Current} 已就绪。");
        if (!string.IsNullOrWhiteSpace(settings.GamePath))
        {
            app.Log.Append("已载入游戏路径：" + settings.GamePath);
            app.AppendCurrentChannelSummary(settings.GamePath);
        }
        ScheduleLogFlush();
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

    private void SaveSettings() => app.SaveSettings();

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
        pendingServerBranch = ServerCatalog.NormalizeBranch(settings.ServerBranch);
        if (string.IsNullOrWhiteSpace(settings.ServerBranch))
            pendingServerBranch = ServerCatalog.DefaultBranch((ServerKind)pendingServerIndex);
        int selectedServer = Array.FindIndex(ServerChoices, c => c.Id == pendingServerBranch);
        if (selectedServer < 0) selectedServer = Array.FindIndex(ServerChoices, c => c.Kind == pendingServerIndex);
        ServerCombo.SelectedIndex = Math.Max(0, selectedServer);
        var display = app.Display.FromSettings(settings);
        WindowModeCombo.SelectedIndex = ClampIndex(display.WindowMode, app.Display.WindowModes.Count);
        ResolutionToggle.IsOn = display.OverrideResolution;
        WidthNumber.Value = display.Width;
        HeightNumber.Value = display.Height;
        PresetCombo.SelectedIndex = app.Display.MatchingPresetIndex(display);
        int languageIndex = Array.FindIndex(LanguageChoices, c => c.Code == settings.Language);
        LanguageCombo.SelectedIndex = Math.Max(0, languageIndex);
        loading = false;
        UpdateResolutionEnabled();
        UpdateArgumentPreview();
        UpdateServerConvertState();
        UpdateVersionCheckEnabled();
    }

    private void RefreshChoiceLabels()
    {
        int serverChoiceIndex = Array.FindIndex(ServerChoices, c => c.Id == pendingServerBranch && c.Enabled);
        if (serverChoiceIndex < 0) serverChoiceIndex = Array.FindIndex(ServerChoices, c => c.Kind == pendingServerIndex && c.Enabled);
        int selected = ServerCombo.SelectedIndex;
        int currentWindowMode = WindowModeCombo.SelectedIndex >= 0
            ? WindowModeCombo.SelectedIndex
            : app.Display.FromSettings(settings).WindowMode;
        int presetIndex = PresetCombo.SelectedIndex >= 0
            ? PresetCombo.SelectedIndex
            : app.Display.MatchingPresetIndex(app.Display.FromSettings(settings));
        bool wasLoading = loading;
        loading = true;
        ServerCombo.ItemsSource = ServerChoices.Select(c => c with { Label = LocalizationService.T(c.Label) }).ToList();
        ServerCombo.SelectedIndex = serverChoiceIndex >= 0 ? serverChoiceIndex : Math.Max(0, selected);
        WindowModeCombo.ItemsSource = app.Display.WindowModes
            .Select(m => new Choice(LocalizationService.T(m.LabelKey), (int)m.Mode)).ToList();
        WindowModeCombo.SelectedIndex = Math.Max(0, Math.Min(currentWindowMode, app.Display.WindowModes.Count - 1));
        PresetCombo.ItemsSource = app.Display.Presets
            .Select(p => p.Width == 0 ? LocalizationService.T("自定义") : p.Label).ToList();
        PresetCombo.SelectedIndex = Math.Max(0, Math.Min(presetIndex, app.Display.Presets.Count - 1));
        loading = wasLoading;
        if (!wasLoading) UpdateServerConvertState();
    }

    private DisplayProfile ReadDisplayProfileFromControls()
    {
        int mode = WindowModeCombo.SelectedIndex >= 0 ? WindowModeCombo.SelectedIndex : settings.WindowMode;
        double width = double.IsFinite(WidthNumber.Value) ? WidthNumber.Value : settings.Width;
        double height = double.IsFinite(HeightNumber.Value) ? HeightNumber.Value : settings.Height;
        return app.Display.Normalize(new DisplayProfile(mode, ResolutionToggle.IsOn, width, height));
    }

    private void CaptureDisplaySettings()
    {
        app.Display.ApplyToSettings(ReadDisplayProfileFromControls(), settings);
    }

    private void UpdateResolutionEnabled()
    {
        if (WindowModeCombo is null || ResolutionToggle is null || PresetCombo is null || WidthNumber is null || HeightNumber is null) return;
        bool enabled = launchInputsEnabled && !app.Launch.IsRunning && !startInProgress && !serverConvertBusy;
        WindowModeCombo.IsEnabled = enabled;
        ResolutionToggle.IsEnabled = enabled;
        PresetCombo.IsEnabled = enabled && ResolutionToggle.IsOn;
        WidthNumber.IsEnabled = enabled && ResolutionToggle.IsOn;
        HeightNumber.IsEnabled = enabled && ResolutionToggle.IsOn;
    }

    private void UpdateArgumentPreview()
    {
        if (LaunchArgumentText is null || WindowModeCombo is null || ResolutionToggle is null || WidthNumber is null || HeightNumber is null) return;
        var args = app.Display.BuildArguments(ReadDisplayProfileFromControls());
        LaunchArgumentText.Text = args.Length == 0
            ? LocalizationService.T("启动参数：无（沿用游戏内窗口设置）")
            : LocalizationService.T("启动参数：") + string.Join(' ', args) + LocalizationService.T("（仅下次启动生效）");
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
        PresetCombo.SelectedIndex = app.Display.MatchingPresetIndex(ReadDisplayProfileFromControls());
        updatingPreset = false;
        SaveSettings();
        UpdateArgumentPreview();
    }

    private void OnPresetChanged(object sender, SelectionChangedEventArgs e)
    {
        if (loading || updatingPreset) return;
        int index = PresetCombo.SelectedIndex;
        if (index >= 0 && index < app.Display.Presets.Count - 1)
        {
            loading = true;
            WidthNumber.Value = app.Display.Presets[index].Width;
            HeightNumber.Value = app.Display.Presets[index].Height;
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
        if (!app.Launch.IsRunning && !startInProgress)
            StatusText.Text = LocalizationService.T("Fluent.RRA Air v" + AirVersion.Current + " · 空闲待命");
        if (string.IsNullOrWhiteSpace(settings.GamePath)) GamePathBox.Text = LocalizationService.T("尚未选择游戏路径");
        ToolTipService.SetToolTip(BrowseButton, string.IsNullOrWhiteSpace(settings.GamePath)
            ? LocalizationService.T("选择 YuanShen.exe 或 GenshinImpact.exe")
            : LocalizationService.F("当前游戏路径：{0}", settings.GamePath));
        UpdateArgumentPreview();
        UpdateServerConvertState();
        UpdateVersionCheckEnabled();
        UpdateVersionStatus();
    }

    private void OnServerChanged(object sender, SelectionChangedEventArgs e)
    {
        if (loading) return;
        if (ServerCombo.SelectedItem is ServerChoice selectedChoice)
        {
            pendingServerIndex = ClampIndex(selectedChoice.Kind, Servers.Length);
            pendingServerBranch = ServerCatalog.NormalizeBranch(selectedChoice.Id);
        }
        serverConvertFeedback = null;
        UpdateServerConvertState();
    }

    private async Task RefreshServerProfileStatusAsync()
    {
        try
        {
            var status = await app.ServerConversion.GetProfileStatusAsync();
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
        bool canInteract = launchInputsEnabled && !app.Launch.IsRunning && !startInProgress && !serverConvertBusy;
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
        if (serverConvertBusy || app.Launch.IsRunning || startInProgress) return;
        int target = pendingServerIndex;
        int active = settings.ServerIndex;
        if (target == active)
        {
            UpdateServerConvertState();
            return;
        }
        if (target == 0)
        {
            var autoResult = await app.ConvertServerAsync(ServerKind.Auto, "auto");
            if (autoResult.Success)
            {
                app.ApplyServerConversion(autoResult);
                serverConvertFeedback = null;
                UpdateServerConvertState();
            }
            UpdateVersionCheckEnabled();
            return;
        }
        if (target == 3 && !serverProfileGlobalConversionAvailable)
        {
            serverConvertFeedback = "未执行：" + serverProfileGlobalConversionReason;
            app.Log.Append("[服务器] " + serverConvertFeedback);
            UpdateServerConvertState();
            return;
        }
        string? directory = Path.GetDirectoryName(settings.GamePath);
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            serverConvertFeedback = "转换失败：请先选择有效的游戏路径。";
            app.Log.Append("[服务器] " + serverConvertFeedback);
            UpdateServerConvertState();
            return;
        }
        var info = app.Installation.Inspect(settings.GamePath);
        if (info is null)
        {
            serverConvertFeedback = "转换失败：请先选择有效的游戏路径。";
            app.Log.Append("[服务器] " + serverConvertFeedback);
            UpdateServerConvertState();
            return;
        }
        string? direction = null;
        if (target == 3)
        {
            if (info.HasCnLayout) direction = "cn-to-os";
            else if (!info.HasGlobalLayout)
            {
                serverConvertFeedback = "转换失败：未找到可用的国服或国际服客户端目录。";
                app.Log.Append("[服务器] " + serverConvertFeedback);
                UpdateServerConvertState();
                return;
            }
        }
        else
        {
            if (info.HasGlobalLayout) direction = "os-to-cn";
            else if (!info.HasCnLayout)
            {
                serverConvertFeedback = "转换失败：未找到可用的国服或国际服客户端目录。";
                app.Log.Append("[服务器] " + serverConvertFeedback);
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

        var stageText = new TextBlock
        {
            Text = target == 2 ? "正在准备官方 B 服组件…"
                : target == 1 ? "正在停用 B 服运行库并准备官服配置…"
                : "正在校验官方区服清单与差异计划…",
            TextWrapping = TextWrapping.Wrap, FontSize = 13,
        };
        var stageDetail = new TextBlock
        {
            Text = direction is not null
                ? (direction == "cn-to-os" ? "CN → Global" : "Global → CN") + " · 官方 Sophon 动态版本差异块"
                : "将写入并回读校验渠道配置，请保持应用开启。",
            Opacity = 0.72, FontSize = 12, TextWrapping = TextWrapping.Wrap,
        };
        var bar = new ProgressBar { Minimum = 0, Maximum = 100, Value = 0, Height = 8, IsIndeterminate = true };
        var panel = new StackPanel { Spacing = 12, MinWidth = 430 };
        panel.Children.Add(stageText);
        panel.Children.Add(bar);
        panel.Children.Add(stageDetail);
        var progressDialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot, RequestedTheme = Root.ActualTheme,
            Title = "正在转换服务器", Content = panel,
            PrimaryButtonText = "转换进行中，请勿关闭…", IsPrimaryButtonEnabled = false,
            DefaultButton = ContentDialogButton.None,
        };
        Task? progressShowing = progressDialog.ShowAsync().AsTask();
        await Task.Delay(180);
        try
        {
            var progress = new Progress<ServerConversionProgress>(p => DispatcherQueue.TryEnqueue(() =>
            {
                if (windowClosed) return;
                if (p.Percent > 0)
                {
                    bar.IsIndeterminate = false;
                    bar.Value = Math.Clamp(p.Percent, 0, 100);
                }
                if (!string.IsNullOrWhiteSpace(p.Message)) stageText.Text = p.Message;
                if (!string.IsNullOrWhiteSpace(p.Detail)) stageDetail.Text = p.Detail;
            }));
            var result = await app.ConvertServerAsync((ServerKind)target, pendingServerBranch, progress, conversionCancellation.Token);
            try { progressDialog.Hide(); } catch { }
            if (progressShowing is not null)
            {
                try { await progressShowing; } catch { }
                progressShowing = null;
            }
            if (result.Success)
            {
                app.ApplyServerConversion(result);
                GamePathBox.Text = settings.GamePath;
                ToolTipService.SetToolTip(BrowseButton, LocalizationService.F("当前游戏路径：{0}", settings.GamePath));
                serverConvertFeedback = $"转换已完成：{targetLabel}。";
                lastVersionReport = null;
                UpdateServerConvertState();
                UpdateVersionStatus();
                UpdateVersionCheckEnabled();
                if (!windowClosed)
                {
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
            }
            else if (result.Cancelled)
            {
                serverConvertFeedback = "转换已取消。";
                UpdateServerConvertState();
            }
            else
            {
                string error = result.Error ?? result.Message;
                serverConvertFeedback = $"转换失败：{error} · 当前生效仍为 {Servers[settings.ServerIndex].Label}";
                UpdateServerConvertState();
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
                                Text = error + "\n\n当前生效仍为：" + Servers[settings.ServerIndex].Label + "\n未完成的变更已回滚。",
                                TextWrapping = TextWrapping.Wrap, MaxWidth = 480,
                            },
                            CloseButtonText = "知道了", DefaultButton = ContentDialogButton.Close,
                        }.ShowAsync();
                    }
                    catch (Exception dialogError)
                    {
                        app.Log.Append("[服务器] 显示失败提示时出错：" + dialogError.Message);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            serverConvertFeedback = $"转换失败：{ex.Message} · 当前生效仍为 {Servers[settings.ServerIndex].Label}";
            app.Log.Append("[服务器] 转换失败：" + ex.Message);
            try { progressDialog.Hide(); } catch { }
            if (progressShowing is not null)
            {
                try { await progressShowing; } catch { }
                progressShowing = null;
            }
        }
        finally
        {
            if (progressShowing is not null)
            {
                try { progressDialog.Hide(); } catch { }
                try { await progressShowing; } catch { }
                progressShowing = null;
            }
            conversionCancellation?.Dispose();
            conversionCancellation = null;
            serverConvertBusy = false;
            SetLaunchInputsEnabled(!app.Launch.IsRunning);
            StartButton.IsEnabled = !app.Launch.IsRunning && !startInProgress;
            UpdateServerConvertState();
            UpdateVersionCheckEnabled();
        }
    }

    private async void OnBrowseClick(object sender, RoutedEventArgs e)
    {
        if (app.Launch.IsRunning || startInProgress || serverConvertBusy) return;
        try
        {
            var picker = new FileOpenPicker();
            picker.FileTypeFilter.Add(".exe");
            var hwnd = WindowNative.GetWindowHandle(this);
            InitializeWithWindow.Initialize(picker, hwnd);
            var file = await picker.PickSingleFileAsync();
            if (file is null) return;
            var info = app.Installation.Inspect(file.Path);
            if (info is null)
            {
                app.Log.Append("[路径] 请选择 YuanShen.exe 或 GenshinImpact.exe。");
                return;
            }
            settings.GamePath = file.Path;
            GamePathBox.Text = file.Path;
            ToolTipService.SetToolTip(BrowseButton, LocalizationService.F("当前游戏路径：{0}", file.Path));
            int detected = (int)info.EffectiveServer;
            settings.ServerIndex = detected;
            settings.ServerBranch = ServerChoices[detected].Id;
            pendingServerIndex = detected;
            pendingServerBranch = settings.ServerBranch;
            loading = true;
            ServerCombo.SelectedIndex = detected;
            loading = false;
            SaveSettings();
            serverConvertFeedback = null;
            lastVersionReport = null;
            app.Log.Append($"已选择游戏路径：{file.Path}");
            app.AppendCurrentChannelSummary(file.Path);
            UpdateServerConvertState();
            UpdateVersionStatus();
            UpdateVersionCheckEnabled();
        }
        catch (Exception ex)
        {
            app.Log.Append($"路径选择不可用：{ex.Message}");
        }
    }

    private async void OnStartClick(object sender, RoutedEventArgs e)
    {
        if (app.Launch.IsRunning || startInProgress) return;
        if (!app.Installation.IsSupportedExecutable(settings.GamePath))
        {
            app.Log.Append("[启动] 请先选择有效的游戏路径（YuanShen.exe 或 GenshinImpact.exe）。");
            StatusText.Text = LocalizationService.T("请先选择有效的游戏路径。");
            return;
        }
        startInProgress = true;
        StartButton.IsEnabled = false;
        try
        {
            StatusText.Text = LocalizationService.T("状态：正在请求管理员 Air Helper…");
            var result = await app.LaunchGameAsync();
            if (result.Success)
            {
                app.Log.Append($"[Host] 游戏已启动（{ServerCatalog.LabelKey((ServerKind)settings.ServerIndex)}）。");
                startInProgress = false;
                StartButton.IsEnabled = false;
                StopButton.IsEnabled = true;
                SetLaunchInputsEnabled(false);
                StatusText.Text = LocalizationService.T("状态：游戏运行中") +
                    $" · Helper PID {result.HelperProcessId}" +
                    (result.GameProcessId > 0 ? $" · Game PID {result.GameProcessId}" : "");
            }
            else
            {
                startInProgress = false;
                StartButton.IsEnabled = true;
                StopButton.IsEnabled = false;
                SetLaunchInputsEnabled(true);
                if (result.Code == LaunchResultCode.InvalidPath)
                    StatusText.Text = LocalizationService.T("请先选择有效的游戏路径。");
                else if (result.HostResult != 0)
                    StatusText.Text = LocalizationService.F("状态：启动失败 ({0})", result.HostResult);
                else
                    StatusText.Text = LocalizationService.T("状态：启动失败，请查看日志");
            }
        }
        catch (Exception ex)
        {
            app.Log.Append($"[启动] Helper 未连接或启动失败：{ex.GetType().Name}: {ex.Message}");
            StatusText.Text = LocalizationService.T("状态：启动失败，请查看日志");
            startInProgress = false;
            StartButton.IsEnabled = true;
            StopButton.IsEnabled = false;
            SetLaunchInputsEnabled(true);
        }
        finally
        {
            UpdateVersionCheckEnabled();
        }
    }

    private void OnLaunchSessionEnded()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            if (windowClosed) return;
            startInProgress = false;
            StartButton.IsEnabled = true;
            StopButton.IsEnabled = false;
            SetLaunchInputsEnabled(true);
            StatusText.Text = LocalizationService.T("状态：已停止，可重新启动");
            UpdateVersionCheckEnabled();
        });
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
        CheckVersionButton.IsEnabled = enabled && !startInProgress && !serverConvertBusy;
        UpdateResolutionEnabled();
        if (enabled) UpdateServerConvertState();
    }

    private async void OnStopClick(object sender, RoutedEventArgs e)
    {
        await app.StopGameAsync(true, "用户请求结束游戏");
    }

    private void UpdateVersionCheckEnabled()
    {
        if (CheckVersionButton is null) return;
        CheckVersionButton.IsEnabled = launchInputsEnabled && !app.Launch.IsRunning && !startInProgress && !serverConvertBusy;
    }

    private void UpdateVersionStatus()
    {
        if (GameVersionStatusText is null) return;
        if (lastVersionReport is null)
        {
            GameVersionStatusText.Text = LocalizationService.T("选择游戏路径后可检查版本");
            return;
        }
        var report = lastVersionReport;
        string latest = report.LatestCn is { Length: > 0 } && report.LatestOs is { Length: > 0 } &&
                        !string.Equals(report.LatestCn, report.LatestOs, StringComparison.Ordinal)
            ? $"{report.LatestCn} / {report.LatestOs}"
            : report.LatestCn ?? report.LatestOs ?? LocalizationService.T("未知");
        string status = report.IsLatest
            ? LocalizationService.T("已是最新版本")
            : report.HasUpdate
                ? LocalizationService.T("官方已有新版本，可按需更新游戏")
                : LocalizationService.T("官方未提供当前版本的构建资料");
        string conversion = report.CanConvertBetweenRegions
            ? LocalizationService.T("官服与国际服同版本资料均已提供")
            : LocalizationService.T("国际服同版本资料暂不完整");
        GameVersionStatusText.Text = LocalizationService.F(
            "本地版本：{0} · 官方最新：{1} · {2}；{3}",
            report.InstalledVersion, latest, status, conversion);
    }

    private async void OnCheckVersionClick(object sender, RoutedEventArgs e)
    {
        if (!app.Installation.IsSupportedExecutable(settings.GamePath))
        {
            GameVersionStatusText.Text = LocalizationService.T("请先选择有效的游戏路径。");
            return;
        }
        CheckVersionButton.IsEnabled = false;
        GameVersionStatusText.Text = LocalizationService.T("版本检查中…");
        try
        {
            lastVersionReport = await app.CheckVersionAsync();
            if (!windowClosed) UpdateVersionStatus();
        }
        catch (Exception ex)
        {
            lastVersionReport = null;
            if (!windowClosed)
                GameVersionStatusText.Text = LocalizationService.F("版本检查失败：{0}", ex.Message);
        }
        finally
        {
            UpdateVersionCheckEnabled();
        }
    }

    private async void OnWindowClosed(object sender, WindowEventArgs args)
    {
        windowClosed = true;
        conversionCancellation?.Cancel();
        Root.ActualThemeChanged -= OnActualThemeChanged;
        AppWindow.Changed -= OnAppWindowChanged;
        Root.Loaded -= OnRootLoaded;
        Closed -= OnWindowClosed;
        app.Log.Changed -= OnLogChanged;
        app.Launch.SessionEnded -= OnLaunchSessionEnded;
        await app.DisposeAsync();
        conversionCancellation?.Dispose();
        conversionCancellation = null;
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

    private void OnLogChanged()
    {
        if (windowClosed || logFlushScheduled) return;
        logFlushScheduled = true;
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, FlushLog);
    }

    private void ScheduleLogFlush()
    {
        if (windowClosed || logFlushScheduled) return;
        logFlushScheduled = true;
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, FlushLog);
    }

    private void FlushLog()
    {
        logFlushScheduled = false;
        if (windowClosed) return;
        LogBox.Text = app.Log.Snapshot;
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
            app.Log.Append("[标题栏] 无法自定义窗口按钮颜色：" + ex.Message);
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
                app.Log.Append("[材质] " + ex.Message);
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
            app.Log.Append("[版本说明] " + ex.Message);
        }
    }
}
