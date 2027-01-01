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
        ["运行日志  ·  Fluent.RRA Air v0.2.1"] = "Run Log  ·  Fluent.RRA Air v0.2.1",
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
        ["Fluent.RRA Air v0.2.1 · 空闲待命"] = "Fluent.RRA Air v0.2.1 · Idle",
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
        ["版本检查"] = "Version Check",
        ["检查版本"] = "Check Version",
        ["选择游戏路径后可检查版本"] = "Choose a game path to check the version",
        ["版本检查中…"] = "Checking version…",
        ["已是最新版本"] = "Up to date",
        ["官方已有新版本，可按需更新游戏"] = "A newer version is available; update the game when convenient",
        ["官方未提供当前版本的构建资料"] = "Official build metadata is not available for the installed version",
        ["官服与国际服同版本资料均已提供"] = "Build metadata for both CN and Global is available for this version",
        ["国际服同版本资料暂不完整"] = "Global build metadata for this version is incomplete",
        ["本地版本：{0} · 官方最新：{1} · {2}；{3}"] = "Installed: {0} · Latest official: {1} · {2}; {3}",
        ["版本检查失败：{0}"] = "Version check failed: {0}",
        ["未知"] = "Unknown",
        ["刷新版本"] = "Refresh",
        ["修复游戏"] = "Repair Game",
        ["预下载"] = "Preload",
        ["本地校验"] = "Verify",
        ["尚未扫描游戏文件。"] = "Game files have not been scanned yet.",
        ["版本校验详情"] = "Version Check Details",
        ["管理游戏客户端、服务器与显示设置。"] = "Manage the game client, server and display settings.",
        ["区服转换资料（可选下载）"] = "Server conversion data (optional download)",
        ["下载 / 更新资料"] = "Download / Update data",
        ["官/B 服为轻量切换；国际服是客户端内容转换，仅在版本化差异包可用时开放。"] = "Official/Bilibili switching is lightweight; Global is a client content conversion and opens only when versioned diff packs are available.",
        ["正在检查云端资料清单…"] = "Checking the cloud profile manifest…",
        ["下载中…"] = "Downloading…",
        ["正在连接官方下载源并校验完整 x64 SDK，请保持网络连接…"] = "Connecting to the official download source and verifying the full x64 SDK. Keep the network connected…",
        ["资料清单不可用："] = "Profile manifest unavailable: ",
        ["下载失败："] = "Download failed: ",
        ["未检测"] = "Not detected",
        ["未检查"] = "Not checked",
        ["缺失"] = "Missing",
        ["无效"] = "Invalid",
        ["未知（版本不一致）"] = "Unknown (version mismatch)",
        ["本地版本：未检测"] = "Local version: Not detected",
        ["最新版本：未检查"] = "Latest version: Not checked",
        ["安装配置版本：未检测"] = "Installed config version: Not detected",
        ["本地版本尚未校验。选择正确游戏路径后点击“本地校验”或“刷新版本”。"] = "The local version has not been validated. Select the correct game path, then click Verify or Refresh.",
        ["官方版本尚未检查。点击“刷新版本”查询官方版本信息。"] = "The official version has not been checked. Click Refresh to query official version information.",
        ["最新版本：{0}"] = "Latest version: {0}",
        ["安装配置版本：{0} · 游戏脚本版本：{1}"] = "Config version: {0} · Script version: {1}",
        ["本地校验：{0}\n官方检查：{1}\n当前客户端：{2} · {3}"] = "Local check: {0}\nOfficial check: {1}\nCurrent client: {2} · {3}",
        ["官方最新版本：{0} · {1}；{2}"] = "Latest official version: {0} · {1}; {2}",
        ["正在查询官方版本信息…"] = "Querying official version information…",
        ["正在读取本地版本信息…"] = "Reading local version information…",
        ["本地校验失败：{0}"] = "Local validation failed: {0}",
        ["正在下载并校验区服转换资料，请稍候…"] = "Downloading and verifying server conversion data, please wait…",
        ["游戏修复暂未开放：当前版本仅提供只读版本检查与本地校验，请使用官方启动器修复游戏。"] = "Game repair is not available yet: this version provides read-only version checks and local verification. Use the official launcher to repair the game.",
        ["游戏更新暂未开放：当前版本仅提供只读版本检查，请使用官方启动器更新游戏。"] = "Game update is not available yet: this version provides read-only version checks. Use the official launcher to update the game.",
        ["预下载暂未开放：当前版本仅提供只读版本检查。"] = "Pre-download is not available yet: this version provides read-only version checks.",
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
        ["运行日志  ·  Fluent.RRA Air v0.2.1"] = "実行ログ  ·  Fluent.RRA Air v0.2.1",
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
        ["Fluent.RRA Air v0.2.1 · 空闲待命"] = "Fluent.RRA Air v0.2.1 · 待機中",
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
        ["版本检查"] = "バージョン確認",
        ["检查版本"] = "バージョンを確認",
        ["选择游戏路径后可检查版本"] = "ゲームパスを選択するとバージョンを確認できます",
        ["版本检查中…"] = "バージョンを確認中…",
        ["已是最新版本"] = "最新バージョンです",
        ["官方已有新版本，可按需更新游戏"] = "新しいバージョンが公開されています。必要に応じてゲームを更新してください",
        ["官方未提供当前版本的构建资料"] = "インストール済みバージョンの公式ビルド情報は未公開です",
        ["官服与国际服同版本资料均已提供"] = "CN と Global の同一バージョンのビルド情報が揃っています",
        ["国际服同版本资料暂不完整"] = "このバージョンの Global ビルド情報は未整備です",
        ["本地版本：{0} · 官方最新：{1} · {2}；{3}"] = "ローカル版：{0} · 公式最新：{1} · {2}；{3}",
        ["版本检查失败：{0}"] = "バージョン確認に失敗しました：{0}",
        ["未知"] = "不明",
        ["刷新版本"] = "再読込",
        ["修复游戏"] = "ゲームを修復",
        ["预下载"] = "事前取得",
        ["本地校验"] = "検証",
        ["尚未扫描游戏文件。"] = "ゲームファイルはまだスキャンされていません。",
        ["版本校验详情"] = "バージョン検証の詳細",
        ["管理游戏客户端、服务器与显示设置。"] = "ゲームクライアント、サーバー、表示設定を管理します。",
        ["区服转换资料（可选下载）"] = "サーバー変換データ（任意ダウンロード）",
        ["下载 / 更新资料"] = "データをダウンロード / 更新",
        ["官/B 服为轻量切换；国际服是客户端内容转换，仅在版本化差异包可用时开放。"] = "公式/B服は軽量切替です。グローバルはクライアント内容の変換で、バージョン化された差分パックが利用可能な場合のみ有効になります。",
        ["正在检查云端资料清单…"] = "クラウドのプロファイル一覧を確認しています…",
        ["下载中…"] = "ダウンロード中…",
        ["正在连接官方下载源并校验完整 x64 SDK，请保持网络连接…"] = "公式ダウンロード元に接続し、完全な x64 SDK を検証しています。ネットワーク接続を維持してください…",
        ["资料清单不可用："] = "プロファイル一覧を利用できません：",
        ["下载失败："] = "ダウンロードに失敗しました：",
        ["未检测"] = "未検出",
        ["未检查"] = "未確認",
        ["缺失"] = "欠落",
        ["无效"] = "無効",
        ["未知（版本不一致）"] = "不明（バージョン不一致）",
        ["本地版本：未检测"] = "ローカルバージョン：未検出",
        ["最新版本：未检查"] = "最新バージョン：未確認",
        ["安装配置版本：未检测"] = "インストール設定バージョン：未検出",
        ["本地版本尚未校验。选择正确游戏路径后点击“本地校验”或“刷新版本”。"] = "ローカルバージョンは未検証です。正しいゲームパスを選択し、「検証」または「再読込」を押してください。",
        ["官方版本尚未检查。点击“刷新版本”查询官方版本信息。"] = "公式バージョンは未確認です。「再読込」を押すと公式バージョン情報を照会します。",
        ["最新版本：{0}"] = "最新バージョン：{0}",
        ["安装配置版本：{0} · 游戏脚本版本：{1}"] = "設定版：{0} · スクリプト版：{1}",
        ["本地校验：{0}\n官方检查：{1}\n当前客户端：{2} · {3}"] = "ローカル検証：{0}\n公式確認：{1}\n現在のクライアント：{2} · {3}",
        ["官方最新版本：{0} · {1}；{2}"] = "公式最新バージョン：{0} · {1}；{2}",
        ["正在查询官方版本信息…"] = "公式バージョン情報を照会しています…",
        ["正在读取本地版本信息…"] = "ローカルバージョン情報を読み取っています…",
        ["本地校验失败：{0}"] = "ローカル検証に失敗しました：{0}",
        ["正在下载并校验区服转换资料，请稍候…"] = "サーバー変換データをダウンロードして検証しています…",
        ["游戏修复暂未开放：当前版本仅提供只读版本检查与本地校验，请使用官方启动器修复游戏。"] = "ゲーム修復は未対応です。このバージョンは読み取り専用のバージョン確認とローカル検証のみを提供します。公式ランチャーでゲームを修復してください。",
        ["游戏更新暂未开放：当前版本仅提供只读版本检查，请使用官方启动器更新游戏。"] = "ゲーム更新は未対応です。このバージョンは読み取り専用のバージョン確認のみを提供します。公式ランチャーでゲームを更新してください。",
        ["预下载暂未开放：当前版本仅提供只读版本检查。"] = "事前ダウンロードは未対応です。このバージョンは読み取り専用のバージョン確認のみを提供します。",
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
            return "Fluent.RRA Air v0.2.1 · What's new since v0.1.1\n\n" +
                "• A brand-new Game Parameters page, laid out like Fluent.RRA: version info and everyday maintenance buttons top left, server switch top right, resolution and window settings below. Everything fits on one screen with no cut-off or crowding.\n" +
                "• A clearer version area: it shows both the installed config version and the game script version. “Refresh” looks up the latest official version, and “Verify” checks that local game files and versions agree. Repair, Update and Preload are placeholders for now and remind you to use the official launcher.\n" +
                "• Server Switch now includes “Server conversion data (optional download)” with a working “Download / Update data” button that fetches and checks the files needed for switching servers.\n" +
                "• Clearer work behind the scenes: launching the game, window and resolution, server switching, file detection, version checks, backups and logs each look after their own part, so changing one area is less likely to affect the others and the app runs more steadily.\n" +
                "• Launching and stopping the game, switching between the three servers, resolution and window modes, both themes, all three materials and the Chinese / English / Japanese interface are all kept. Existing settings, backups and conversion data carry over without reconfiguration.";
        }
        if (CurrentLanguage == Japanese)
        {
            return "Fluent.RRA Air v0.2.1 · v0.1.1 からの更新\n\n" +
                "• Fluent.RRA と同じ配置の新しい「ゲームパラメータ」ページ：左上にバージョン情報とよく使うメンテナンスボタン、右上にサーバー切替、下に解像度とウィンドウ設定を置き、すべてが画面内に収まるようになりました。\n" +
                "• バージョン欄が見やすくなりました：インストール設定バージョンとゲームスクリプトバージョンを並べて表示します。「再読込」で公式の最新版を確認し、「検証」でローカルのファイルとバージョンの整合性を確認できます。修復・更新・事前取得ボタンは現在配置のみで、押すと公式ランチャーの利用を案内します。\n" +
                "• サーバー切替に「サーバー変換データ（任意ダウンロード）」を追加し、「データをダウンロード / 更新」ボタンから切替に必要なファイルを取得して検証できるようになりました。\n" +
                "• 裏側の役割を整理：ゲーム起動、ウィンドウと解像度、サーバー切替、ファイル認識、バージョン確認、バックアップ、ログがそれぞれ担当範囲を持ち、1 か所の変更が他へ影響しにくくなり、動作が安定しました。\n" +
                "• ゲームの起動と終了、3 サーバーの切替、解像度とウィンドウモード、2 種類のテーマ、3 種類の素材、中国語 / 英語 / 日本語 UI はすべてそのままです。既存の設定、バックアップ、変換データも引き継がれます。";
        }
        return "Fluent.RRA Air v0.2.1 · 从 v0.1.1 以来的更新\n\n" +
            "• 全新的“游戏参数”页，按 Fluent.RRA 的样式排布：上方左边是版本信息和常用维护按钮，右边是服务器切换，下方是分辨率和窗口设置。所有内容一屏显示，不再被截断，也不会挤在一起。\n" +
            "• 版本栏更直观：同时显示安装配置版本和游戏脚本版本。“刷新版本”可查询官方最新版本，“本地校验”可检查本机游戏文件是否完整、版本是否一致。修复、更新、预下载按钮目前只占位置，点击会提示使用官方启动器。\n" +
            "• 服务器切换新增“区服转换资料（可选下载）”，点击“下载 / 更新资料”即可获取并检查换服所需的文件。\n" +
            "• 后台分工更清楚：启动游戏、窗口与分辨率、换服、文件识别、版本检查、备份和日志各自负责一块，改动其中一个功能不容易波及其他功能，运行更稳定。\n" +
            "• 启动与结束游戏、三服切换、分辨率与窗口模式、两套主题、三种材质和中文 / English / 日本語界面全部保留；原有设置、备份和转换资料继续沿用，无需重新配置。";
    }
}
