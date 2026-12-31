using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace Fluent.RRA.Air;

/// <summary>Lightweight trilingual resources for Fluent.RRA Air (Chinese source keys).</summary>
public static class LocalizationService
{
    private const string Chinese = "zh-CN";
    private const string English = "en-US";
    private const string Japanese = "ja-JP";
    public static string CurrentLanguage { get; private set; } = Chinese;

    private static readonly Dictionary<string, string> En = new()
    {
        ["主页"] = "Home",
        ["游戏参数"] = "Game Setup",
        ["设置"] = "Settings",
        ["Fluent.RRA Air · 轻量启动与转服"] = "Fluent.RRA Air · Lightweight launcher & server switch",
        ["Fluent.RRA Air · 正在准备界面…"] = "Fluent.RRA Air · Preparing the interface…",
        ["Fluent.RRA Air · 启动与转服已就绪"] = "Fluent.RRA Air · Launch and server switch ready",
        ["启动与运行"] = "Launch & Session",
        ["启动游戏"] = "Launch Game",
        ["结束游戏"] = "End Game",
        ["状态：就绪"] = "Status: Ready",
        ["运行日志  ·  Fluent.RRA Air v0.1.0"] = "Run Log  ·  Fluent.RRA Air v0.1.0",
        ["管理游戏客户端与服务器切换。"] = "Manage the game client and server selection.",
        ["选择游戏路径"] = "Choose Game Path",
        ["尚未选择游戏路径"] = "No game path selected",
        ["客户端与区服"] = "Client & Channel",
        ["服务器切换"] = "Server Switch",
        ["切换服务器（官服 / B服 / 国际服）"] = "Switch server (Official / Bilibili / Global)",
        ["转换"] = "Convert",
        ["转换资料状态"] = "Conversion Data",
        ["正在检查转换资料…"] = "Checking conversion data…",
        ["官/B 服为渠道配置切换；国际服为客户端内容转换。"] = "Official/Bilibili switch the channel configuration; Global uses a client content conversion.",
        ["转换说明"] = "How Conversion Works",
        ["选择游戏路径后，在服务器下拉框选择目标区服，再点击“转换”。转换期间请勿启动游戏；所有修改都会在确认成功后生效。国服官服与 B 服仅切换 config.ini 渠道（B 服会下载并校验官方运行库）；国际服通过官方客户端差异完成转换，旧文件保留在本地备份目录。"] = "Choose the game path, pick the target server from the dropdown, then click Convert. Do not launch the game during conversion; changes take effect only after verification. Official CN and Bilibili switch the config.ini channel only (Bilibili downloads and verifies the official runtime); Global converts the client with official client diffs and keeps previous files in a local backup directory.",
        ["外观、语言与版本信息。"] = "Appearance, language and version information.",
        ["软件语言"] = "Language",
        ["选择 Fluent.RRA Air 的界面语言。"] = "Choose the interface language for Fluent.RRA Air.",
        ["外观模式"] = "Appearance",
        ["选择界面外观模式。"] = "Choose the interface appearance.",
        ["界面材质"] = "Window Material",
        ["选择窗口背景材质。"] = "Choose the window backdrop material.",
        ["版本说明"] = "Release Notes",
        ["查看当前版本的更新说明。"] = "View the notes for this release.",
        ["查看版本说明"] = "View Release Notes",
        ["关闭对话框"] = "Close",
        ["云母"] = "Mica",
        ["云母 Alt"] = "Mica Alt",
        ["桌面亚克力"] = "Desktop Acrylic",
        ["跟随系统"] = "Follow System",
        ["浅色"] = "Light",
        ["深色"] = "Dark",
        ["自动 · 不修改渠道"] = "Auto · Leave channel unchanged",
        ["自动（保持 config.ini）"] = "Auto (keep config.ini)",
        ["官服 · Official"] = "Official CN · Official",
        ["官方服（国服）"] = "Official CN",
        ["B服 · Bilibili"] = "Bilibili · Bilibili",
        ["渠道服（Bilibili）"] = "Bilibili",
        ["国际服 · Global"] = "Global · Official",
        ["国际服（Global）"] = "Global",
        ["状态：已停止，可重新启动"] = "Status: Stopped — ready to launch again",
        ["状态：游戏运行中"] = "Status: Game running",
        ["正在转换服务器，请稍候…"] = "Converting server, please wait…",
        ["国际服转换尚未开放：{0}"] = "Global conversion is not available yet: {0}",
        ["待转换：{0} → 当前生效：{1} · 点击“转换”生效"] = "Pending: {0} → Active: {1} · Click Convert to apply",
        ["当前生效：{0}"] = "Active: {0}",
        ["当前游戏路径：{0}"] = "Current game path: {0}",
        ["选择 YuanShen.exe 或 GenshinImpact.exe"] = "Choose YuanShen.exe or GenshinImpact.exe",
        ["状态：准备就绪"] = "Status: Ready",
        ["状态：正在请求管理员 Air Helper…"] = "Status: Requesting the Air Helper…",
        ["状态：正在通过 Helper 启动游戏…"] = "Status: Launching the game through the Helper…",
        ["状态：启动失败，请查看日志"] = "Status: Launch failed — see the log",
        ["Fluent.RRA Air v0.1.0 · 空闲待命"] = "Fluent.RRA Air v0.1.0 · Idle",
        ["自动模式：后续启动将保持 config.ini 渠道不变。"] = "Auto mode: future launches leave the config.ini channel unchanged.",
        ["请先选择有效的游戏路径。"] = "Please choose a valid game path first.",
        ["状态：启动失败 ({0})"] = "Status: Launch failed ({0})",
        ["分辨率与窗口"] = "Resolution & Window",
        ["窗口模式"] = "Window Mode",
        ["不调整（沿用游戏设置）"] = "Keep (use in-game settings)",
        ["窗口化"] = "Windowed",
        ["无边框窗口"] = "Borderless Window",
        ["全屏"] = "Fullscreen",
        ["独占全屏"] = "Exclusive Fullscreen",
        ["分辨率预设"] = "Resolution Preset",
        ["宽度"] = "Width",
        ["高度"] = "Height",
        ["自定义"] = "Custom",
        ["指定游戏分辨率"] = "Override Game Resolution",
        ["启用"] = "On",
        ["关闭"] = "Off",
        ["启动参数：无（沿用游戏内窗口设置）"] = "Launch arguments: none (use in-game window settings)",
        ["启动参数："] = "Launch arguments: ",
        ["（仅下次启动生效）"] = " (applies on next launch only)",
        ["官服（国服）"] = "Official CN",
        ["渠道服（Bilibili）"] = "Bilibili",
        ["国际服（Global）"] = "Global",
    };

    private static readonly Dictionary<string, string> Ja = new()
    {
        ["主页"] = "ホーム",
        ["游戏参数"] = "ゲーム設定",
        ["设置"] = "設定",
        ["Fluent.RRA Air · 轻量启动与转服"] = "Fluent.RRA Air · 軽量ランチャーとサーバー切替",
        ["Fluent.RRA Air · 正在准备界面…"] = "Fluent.RRA Air · 画面を準備しています…",
        ["Fluent.RRA Air · 启动与转服已就绪"] = "Fluent.RRA Air · 起動とサーバー切替の準備完了",
        ["启动与运行"] = "起動と実行",
        ["启动游戏"] = "ゲームを起動",
        ["结束游戏"] = "ゲームを終了",
        ["状态：就绪"] = "状態：準備完了",
        ["运行日志  ·  Fluent.RRA Air v0.1.0"] = "実行ログ  ·  Fluent.RRA Air v0.1.0",
        ["管理游戏客户端与服务器切换。"] = "ゲームクライアントとサーバー切替を管理します。",
        ["选择游戏路径"] = "ゲームのパスを選択",
        ["尚未选择游戏路径"] = "ゲームのパスが未選択です",
        ["客户端与区服"] = "クライアントとサーバー",
        ["服务器切换"] = "サーバー切替",
        ["切换服务器（官服 / B服 / 国际服）"] = "サーバー切替（公式 / Bilibili / グローバル）",
        ["转换"] = "変換",
        ["转换资料状态"] = "変換データ",
        ["正在检查转换资料…"] = "変換データを確認しています…",
        ["官/B 服为渠道配置切换；国际服为客户端内容转换。"] = "公式/Bilibili はチャネル設定の切替、グローバルはクライアント内容の変換です。",
        ["转换说明"] = "変換について",
        ["选择游戏路径后，在服务器下拉框选择目标区服，再点击“转换”。转换期间请勿启动游戏；所有修改都会在确认成功后生效。国服官服与 B 服仅切换 config.ini 渠道（B 服会下载并校验官方运行库）；国际服通过官方客户端差异完成转换，旧文件保留在本地备份目录。"] = "ゲームのパスを選択し、対象サーバーを選んで「変換」を押してください。変換中はゲームを起動しないでください。変更は検証成功後に反映されます。中国公式と Bilibili は config.ini のチャネルのみ切替（Bilibili は公式ランタイムをダウンロードして検証）、グローバルは公式クライアント差分で変換し、旧ファイルはローカルのバックアップに保持されます。",
        ["外观、语言与版本信息。"] = "外観、言語、バージョン情報。",
        ["软件语言"] = "言語",
        ["选择 Fluent.RRA Air 的界面语言。"] = "Fluent.RRA Air の表示言語を選択します。",
        ["外观模式"] = "外観モード",
        ["选择界面外观模式。"] = "画面の外観モードを選択します。",
        ["界面材质"] = "ウィンドウ素材",
        ["选择窗口背景材质。"] = "ウィンドウ背景の素材を選択します。",
        ["版本说明"] = "バージョン情報",
        ["查看当前版本的更新说明。"] = "このバージョンの更新内容を表示します。",
        ["查看版本说明"] = "バージョン情報を表示",
        ["关闭对话框"] = "閉じる",
        ["云母"] = "Mica",
        ["云母 Alt"] = "Mica Alt",
        ["桌面亚克力"] = "デスクトップ Acrylic",
        ["跟随系统"] = "システムに従う",
        ["浅色"] = "ライト",
        ["深色"] = "ダーク",
        ["自动 · 不修改渠道"] = "自動 · チャネルを変更しない",
        ["自动（保持 config.ini）"] = "自動（config.ini を保持）",
        ["官服 · Official"] = "中国公式 · Official",
        ["官方服（国服）"] = "中国公式",
        ["B服 · Bilibili"] = "Bilibili · Bilibili",
        ["渠道服（Bilibili）"] = "Bilibili",
        ["国际服 · Global"] = "グローバル · Official",
        ["国际服（Global）"] = "グローバル",
        ["状态：已停止，可重新启动"] = "状態：停止済み — 再起動できます",
        ["状态：游戏运行中"] = "状態：ゲーム実行中",
        ["正在转换服务器，请稍候…"] = "サーバーを変換しています。お待ちください…",
        ["国际服转换尚未开放：{0}"] = "グローバル変換はまだ利用できません：{0}",
        ["待转换：{0} → 当前生效：{1} · 点击“转换”生效"] = "変換待ち：{0} → 現在有効：{1} · 「変換」で適用",
        ["当前生效：{0}"] = "現在有効：{0}",
        ["当前游戏路径：{0}"] = "現在のゲームパス：{0}",
        ["选择 YuanShen.exe 或 GenshinImpact.exe"] = "YuanShen.exe または GenshinImpact.exe を選択",
        ["状态：准备就绪"] = "状態：準備完了",
        ["状态：正在请求管理员 Air Helper…"] = "状態：Air Helper を要求しています…",
        ["状态：正在通过 Helper 启动游戏…"] = "状態：Helper 経由でゲームを起動しています…",
        ["状态：启动失败，请查看日志"] = "状態：起動に失敗しました。ログを確認してください",
        ["Fluent.RRA Air v0.1.0 · 空闲待命"] = "Fluent.RRA Air v0.1.0 · 待機中",
        ["自动模式：后续启动将保持 config.ini 渠道不变。"] = "自動モード：次回以降の起動では config.ini のチャネルを変更しません。",
        ["请先选择有效的游戏路径。"] = "先に有効なゲームパスを選択してください。",
        ["状态：启动失败 ({0})"] = "状態：起動に失敗しました ({0})",
        ["分辨率与窗口"] = "解像度とウィンドウ",
        ["窗口模式"] = "ウィンドウモード",
        ["不调整（沿用游戏设置）"] = "変更しない（ゲーム内設定を使用）",
        ["窗口化"] = "ウィンドウ",
        ["无边框窗口"] = "ボーダーレスウィンドウ",
        ["全屏"] = "フルスクリーン",
        ["独占全屏"] = "排他フルスクリーン",
        ["分辨率预设"] = "解像度プリセット",
        ["宽度"] = "幅",
        ["高度"] = "高さ",
        ["自定义"] = "カスタム",
        ["指定游戏分辨率"] = "ゲーム解像度を指定",
        ["启用"] = "有効",
        ["关闭"] = "無効",
        ["启动参数：无（沿用游戏内窗口设置）"] = "起動引数：なし（ゲーム内のウィンドウ設定を使用）",
        ["启动参数："] = "起動引数：",
        ["（仅下次启动生效）"] = "（次回起動時のみ有効）",
    };

    public static void SetLanguage(string? language)
    {
        CurrentLanguage = language is English or Japanese ? language : Chinese;
    }

    public static string T(string zh)
    {
        if (CurrentLanguage == English && En.TryGetValue(zh, out string? en)) return en;
        if (CurrentLanguage == Japanese && Ja.TryGetValue(zh, out string? ja)) return ja;
        return zh;
    }

    public static string F(string zhTemplate, params object?[] args) =>
        string.Format(System.Globalization.CultureInfo.InvariantCulture, T(zhTemplate), args);

    private static string Source(string text)
    {
        if (En.ContainsKey(text) || Ja.ContainsKey(text)) return text;
        string? enKey = En.FirstOrDefault(p => p.Value == text).Key;
        if (enKey is not null) return enKey;
        foreach (var pair in Ja)
        {
            if (pair.Value == text) return pair.Key;
        }
        return text;
    }

    public static void ApplyToTree(DependencyObject root)
    {
        switch (root)
        {
            case TextBlock tb when !string.IsNullOrEmpty(tb.Text):
                tb.Text = T(Source(tb.Text)); break;
            case Button b when b.Content is string bs:
                b.Content = T(Source(bs)); break;
            case ToggleButton tb when tb.Content is string ts:
                tb.Content = T(Source(ts)); break;
            case NavigationViewItem n when n.Content is string ns:
                n.Content = T(Source(ns)); break;
            case ToggleSwitch ts:
                if (ts.Header is string h) ts.Header = T(Source(h));
                if (ts.OnContent is string on) ts.OnContent = T(Source(on));
                if (ts.OffContent is string off) ts.OffContent = T(Source(off));
                break;
            case TextBox box when !string.IsNullOrEmpty(box.PlaceholderText):
                box.PlaceholderText = T(Source(box.PlaceholderText)); break;
        }
        int children = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < children; i++) ApplyToTree(VisualTreeHelper.GetChild(root, i));
    }

    public static string ReleaseNotes(string? language)
    {
        SetLanguage(language);
        if (CurrentLanguage == English)
        {
            return "Fluent.RRA Air v0.1.0\n\n" +
                "• Lightweight launcher: start and stop the game and follow its running state.\n" +
                "• Server switch: Auto, Official CN, Bilibili and Global. Official CN / Bilibili update the config.ini channel; Bilibili also downloads and verifies the official runtime. Global uses the official client difference conversion.\n" +
                "• config.ini is backed up before it changes; incomplete channel changes roll back automatically; the client conversion verifies every rebuilt file before committing.\n" +
                "• Sakura Reverie / Starry Nocturne themes, Mica, Mica Alt and Desktop Acrylic materials, and Chinese / English / Japanese UI.";
        }
        if (CurrentLanguage == Japanese)
        {
            return "Fluent.RRA Air v0.1.0\n\n" +
                "• 軽量ランチャー：ゲームの起動・終了と実行状態を表示します。\n" +
                "• サーバー切替：自動、中国公式、Bilibili、グローバル。中国公式 / Bilibili は config.ini のチャネルを切り替え、Bilibili は公式ランタイムもダウンロードして検証します。グローバルは公式クライアント差分で変換します。\n" +
                "• config.ini は変更前にバックアップされ、未完了のチャネル変更は自動でロールバックされます。クライアント変換は再構築した全ファイルを検証してから確定します。\n" +
                "• 桜夢色 / 星夜闇色のテーマ、Mica・Mica Alt・デスクトップ Acrylic 素材、中国語 / 英語 / 日本語 UI。";
        }
        return "Fluent.RRA Air v0.1.0\n\n" +
            "• 轻量启动：启动、结束游戏并实时显示运行状态。\n" +
            "• 服务器切换：自动、官方服（国服）、B 服（Bilibili）、国际服（Global）。官服与 B 服仅切换 config.ini 渠道，B 服还会下载并校验官方运行库；国际服使用官方客户端差异转换。\n" +
            "• 修改 config.ini 前自动备份；未完成的渠道变更会自动回滚；客户端转换在提交前校验全部重建文件。\n" +
            "• 绯樱梦色 / 星夜深色双主题，云母、云母 Alt、桌面亚克力材质，以及中文 / English / 日本語界面。";
    }
}
