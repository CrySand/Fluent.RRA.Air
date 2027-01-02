<p align="center">
  <img src="docs/assets/readme-banner.png" alt="Fluent.RRA Air — 轻量启动 · 三服切换 · 分辨率与窗口" width="100%">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/version-v0.2.3-38bdf8?style=flat-square" alt="Version v0.2.3">
  <img src="https://img.shields.io/badge/platform-Windows%2010%202004%2B%20%C2%B7%20x64-2563eb?style=flat-square&logo=windows11&logoColor=white" alt="Windows 10 2004+ x64">
  <img src="https://img.shields.io/badge/UI-WinUI%203%20%C2%B7%20Windows%20App%20SDK%202.7.2-6366f1?style=flat-square" alt="WinUI 3 · Windows App SDK 2.7.2">
  <img src="https://img.shields.io/badge/.NET-10%20self--contained-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 10 self-contained">
  <img src="https://img.shields.io/badge/languages-ZH%20%7C%20EN%20%7C%20JA-0ea5e9?style=flat-square" alt="简体中文 / English / 日本語">
  <img src="https://img.shields.io/badge/license-MIT-10b981?style=flat-square" alt="MIT">
</p>

## 📖 简介 / Introduction

**Fluent.RRA Air** 是面向 Windows 10/11 x64 的轻量原神桌面启动器，延续 **Fluent.RRA** 的界面语言与视觉风格。它专注于：**启动游戏**、**切换服务器**、**分辨率与窗口模式**，提供只读的**版本检查**与**本地校验**能力。“游戏参数”页按 Fluent.RRA 的布局排布：版本与维护、服务器切换、分辨率与窗口一屏看全；侧边栏底部、“设置”上方新增“更新软件”，可比较当前版本与 Git 仓库最新版本，并在每次打开软件时提醒新版本。

从 **v0.2.0** 起，Air 采用前后端分离的模块化架构：核心能力位于独立的 `AirCore` 类库，界面只负责显示与事件转发；启动、画面、区服转换、客户端识别、版本检查、软件更新、备份与日志诊断各自拥有明确边界，维护其中一个模块不再牵动全部功能。

它的两套独立美术主题是 **绯樱梦色 Sakura Reverie**（珍珠樱粉、淡紫薄雾、莓玫瑰与兰花紫）与 **星夜幻境 Starry Nocturne**（靛蓝暗部、群青到暮紫、极光青与薰衣草），支持简体中文、English 与 日本語。

**Fluent.RRA Air** is a lightweight Genshin Impact desktop launcher for Windows 10/11 x64, sharing the visual language of Fluent.RRA. It focuses on **launching the game**, **switching servers**, **resolution and window modes**, plus read-only **version check and local verification**. The Game Parameters page follows the Fluent.RRA layout: version and maintenance, server switch, and resolution and window settings all fit on one screen. The sidebar footer above Settings now has “Update Software”, which compares the running version with the latest Git release and reminds you once per launch when a newer version exists. Since v0.2.0 the backend lives in the separate `AirCore` library with eight independent modules; the WinUI layer only renders state and forwards events.

> [!NOTE]
> 当前版本 **v0.2.3**。旧版用户的设置、`config.ini` 备份与客户端转换缓存会原样沿用，无需重新配置或重新转换。

## ✨ 亮点 / Highlights

| | 体验 | 说明 |
|---|---|---|
| 🚀 | **启动与运行** | 选择 `YuanShen.exe` 或 `GenshinImpact.exe` 后按需启动，实时显示运行状态、游戏 PID 与日志；可随时结束本次游戏会话。 |
| ⬆️ | **更新软件** | 侧边栏底部、“设置”上方新增 **更新软件**：检查当前版本并与 Git 仓库最新版本比对，弹窗显示当前版本、Git 最新版本与检查结果，按钮链接到 Git 仓库 / 发布页。发现新版本时只在每次打开软件时提醒一次，不会在使用途中重复提醒，也不自动下载或安装。 |
| 🪟 | **分辨率与窗口** | 沿用游戏内设置，或选择窗口化、无边框窗口、全屏、独占全屏；可指定 1280×720 至 3840×2160 预设或自定义宽高，并在页面上直接预览启动参数。仅下次启动生效。 |
| 🔁 | **三服切换** | **官方服（国服）**、**B服（Bilibili）**、**国际服（Global）**，外加不修改 `config.ini` 的自动模式。国服官服与 B 服切换渠道配置；国际服通过官方客户端差异完成内容转换。 |
| 🧭 | **版本检查（只读）** | 在“游戏参数”页读取本地游戏版本，对照官方国服 / 国际服最新版本，并说明当前版本是否已具备官服与国际服同版本转换资料。v0.2.3 起可一键“刷新版本”“本地校验”，并可下载 / 更新区服转换资料；不会自动替换或修复游戏客户端。 |
| 💾 | **有备份的修改** | `config.ini` 修改前先写入备份，失败回滚；国际服客户端转换在隔离目录逐文件校验后才提交，旧文件保留在本地转换备份中。 |
| 🎨 | **绯樱梦色 · 默认浅色** | 珍珠樱粉渐变到淡紫薄雾，原创飘瓣与光斑叠层；莓玫瑰主按钮、兰花紫强调与浅底深字日志。 |
| 🌌 | **星夜幻境 · 可选深色** | 靛蓝暗部、蓝紫至暮紫夜空与原创星幕；薰衣草主按钮、极光青强调与暖白文字，支持跟随系统。 |
| 🪟 | **现代 Fluent 界面** | WinUI 3 原生控件，云母 / 云母 Alt / 桌面亚克力材质，浅色、深色、跟随系统三种外观。 |
| 🌏 | **真正可用的三语界面** | 简体中文、English、日本語运行时切换并持久化；静态页面、下拉选项、动态状态、启动参数预览、版本检查状态与版本说明同步更新。 |
| 🧱 | **模块化工程边界** | `AirCore` 提供八个独立模块与组合根，WinUI 只保留界面与事件转发；Helper、MetaService、原生 Host 各负其责。旧版设置、备份、缓存路径与协议保持不变。 |

## 🖼️ 界面预览 / Gallery

以下画面取自 **Fluent.RRA Air** v0.2.3 实机窗口（约 1280×720）；“游戏参数”页已按 Fluent.RRA 原版布局重新排布，侧边栏底部、“设置”上方新增“更新软件”。

### 🌸 绯樱梦色 · 默认浅色

| 🏠 主页 | 🎮 游戏参数 |
| :---: | :---: |
| ![主页：启动与运行状态](docs/assets/air-home-light.png) | ![游戏参数：客户端、服务器切换、分辨率与窗口](docs/assets/air-game-setup.png) |
| 启动、结束与运行日志集中在清透珍珠面板，空闲保持静默。 | 选择客户端路径，切换服务器，设置窗口模式与分辨率；v0.2.3 起一屏展示版本维护、服务器切换与分辨率设置。 |

| ⚙️ 设置 | 🌏 English Settings |
| :---: | :---: |
| ![设置：语言、外观、材质与版本说明](docs/assets/air-settings-light.png) | ![English settings](docs/assets/air-settings-english.png) |
| 三语、双主题与背景材质统一在一页。 | 运行时切换语言后，页面文案与下拉选项同步变化。 |

| ⬆️ 更新软件 | ⬆️ Update Software |
| :---: | :---: |
| ![更新软件：当前版本与 Git 最新版本对比](docs/assets/air-update-software.png) | ![Update Software dialog](docs/assets/air-update-software.png) |
| 侧边栏底部、“设置”上方的“更新软件”弹窗：显示当前版本、Git 最新版本与检查结果；有新版时主按钮前往 Git 发布页，已是最新时打开 Git 仓库。 | Clicking “Update Software” above Settings shows the current version, the latest Git version and the result, with a button linking to the Git repository. |

### 🌌 星夜幻境 · 深色模式

<p align="center"><img src="docs/assets/readme-banner-dark.png" alt="Starry Nocturne dark theme" width="100%"></p>

| 🌠 星幕主页 | 🌙 暮紫设置 |
| :---: | :---: |
| ![星夜深色主页](docs/assets/air-home-dark.png) | ![星夜深色设置](docs/assets/air-settings-dark.png) |
| 靛蓝到暮紫的夜空、星点与极光青按钮。 | 同一套语义色令牌驱动标准控件、下拉飞框与卡片。 |

## 🚀 快速开始 / Quick Start

从 **[Releases](https://github.com/CrySand/Fluent.RRA.Air/releases/latest)** 选择任一方式：

- **安装器（推荐）**：运行 `Fluent.RRA.Air-Setup-v0.2.3-win-x64.exe`，按用户安装到 `%LOCALAPPDATA%\Programs\Fluent.RRA.Air`，无需管理员权限；沿用 v0.1.x 的同一 `AppId` 与安装目录，升级时保留程序目录中的设置、备份与转换缓存。安装器启动时不会自动打开任何 HTML 或页面。
- **便携版**：下载 `Fluent.RRA.Air-v0.2.3-win-x64-portable.zip`，解压到可写目录后运行 `Fluent.RRA.Air.exe`。

> 使用说明书：[文字版](docs/UserManual-v0.2.3.md)
> 更新公告：[v0.1.1 → v0.2.3](docs/Release-Announcement-v0.1.1-to-v0.2.3.md)

> **更新软件**：点击侧边栏底部的 **更新软件** 可随时比较当前版本与 Git 仓库最新版本；当 Git 上有新版本时，每次打开软件会提醒一次，不会在使用途中重复弹出。检查为只读，更新需前往 Git 仓库手动下载。

1. 首次启动进入 **游戏参数**，点击 **选择游戏路径**，选择国服 `YuanShen.exe` 或国际服 `GenshinImpact.exe`。
2. 应用会读取当前可执行文件与 `config.ini` 的渠道，并据此显示“当前生效”的服务器。
3. 在“游戏参数”页点击版本栏下的 **刷新版本** 可查询官方最新版本；点击 **本地校验** 可检查本机游戏文件、安装配置版本与游戏脚本版本是否一致。两项操作都只读取信息，不会修改游戏文件。
4. 在 **服务器切换** 选择目标区服，点击 **转换**。国服官服与 B 服的切换是配置写入，不检查游戏版本；B 服首次转换会下载并校验约 155 MiB 的官方运行库。国际服会按本地已安装版本读取官方 CN / Global 同版本清单并下载校验差异块，不再要求跟随当前官方主分支版本；如果官方尚未提供该版本，会在改动任何游戏文件前说明原因并停止。客户端体积较大，请预留足够磁盘空间与时间。
5. 在 **分辨率与窗口** 选择窗口模式；需要时打开 **指定游戏分辨率** 并选择预设或填写宽高。启动参数预览仅对下次启动生效。
6. 回到 **主页** 点击 **启动游戏**。首次启动会按需弹出 UAC 提示以启动管理员 Helper，请核对程序路径；游戏结束或点击 **结束游戏** 后 Helper 自动退出。

| 项目 | 建议 / 说明 |
|---|---|
| 操作系统 | Windows 10 build 19041+ / Windows 11，x64 |
| 运行时 | 随包自带 .NET 10 与 Windows App SDK 2.7.2；系统需要可用的 WebView2 Runtime（Windows 11 通常已内置） |
| 显示 | 建议 16:9；默认窗口 1280×720，可调整但不可最大化 |
| 游戏路径 | 国服客户端的 `YuanShen.exe` 或国际服客户端的 `GenshinImpact.exe`；不强制固定安装盘符 |
| 权限 | 应用本体普通权限；写入游戏目录或启动游戏时由 Helper 按需请求管理员权限 |
| 配置位置 | 设置文件 `Fluent.RRA.Air.settings.json` 位于程序目录；`config.ini` 备份位于程序目录的 `backups\` |
| 外观 | 设置中可切换三语、深色 / 浅色 / 跟随系统，以及云母、云母 Alt、桌面亚克力 |

## 🧩 功能地图 / Feature Map

### 🚀 启动游戏（Launch）

| 功能 | 用户能做什么 |
|---|---|
| **启动游戏** | 按当前保存的服务器与窗口/分辨率设置启动游戏；启动时按当前服务器写入或保持 `config.ini` 渠道。 |
| **结束游戏** | 结束本次由 Helper 启动的游戏进程，释放 Helper 与会话。 |
| **状态与日志** | 实时显示 Helper PID、游戏 PID、运行状态；启动失败、配置修改与备份路径均写入主页日志。 |
| **路径识别** | 选择可执行文件后自动识别国服/国际服入口，并读取 `config.ini` 的 `channel` / `sub_channel` / `cps` 摘要。 |

### 🪟 分辨率与窗口（Display）

| 选项 | 生成的启动参数（仅在勾选时附加） |
|---|---|
| 不调整（沿用游戏设置） | 不附加窗口模式参数 |
| 窗口化 | `-screen-fullscreen 0` |
| 无边框窗口 | `-popupwindow -screen-fullscreen 0` |
| 全屏 | `-screen-fullscreen 1` |
| 独占全屏 | `-window-mode exclusive -screen-fullscreen 1` |
| 指定游戏分辨率（启用后） | 追加 `-screen-width <宽度> -screen-height <高度>` |

预设包含 1280×720、1366×768、1600×900、1920×1080、2560×1440、3840×2160 与自定义。宽度允许 320–7680，高度允许 180–4320；也可以直接修改宽高数值，预设会自动切换为“自定义”。设置持久化保存，并在下一次启动时生效。

### 🔁 区服转换（ServerConversion）

| 目标 | 行为 |
|---|---|
| **自动（保持 config.ini）** | 不修改渠道配置，后续启动完全沿用游戏自己的 `config.ini`。 |
| **官方服（国服）** | 写入 `channel=1` / `sub_channel=1` / `cps=mihoyo`；停用目录中的 B 服运行库（`PCGameSDK.dll` 与 `BLPlatform64`）。 |
| **B服（Bilibili）** | 写入 `channel=14` / `sub_channel=0` / `cps=bilibili`；自动下载、解压并校验官方 `PCGameSDK` 5.1.0 运行库，再安装到 `YuanShen_Data\Plugins`。 |
| **国际服（Global）** | 按本地已安装版本向官方 Sophon 查询 CN / Global 同一版本的构建与清单，动态生成差异计划；下载并校验差异块，在隔离目录重建目标文件并逐文件校验，通过后才提交客户端与 `config.ini`。不再强制绑定当前官方主分支版本；反向切回国服时执行同一流程的 Global→CN 方向。 |

- 所有 `config.ini` 修改前都会在程序目录 `backups\` 生成带时间戳的备份；内容未变化时不重复改写。
- 国服官方 / B 服切换使用事务式插件变更，失败会自动回滚。
- 国际服客户端内容转换首次运行需联网下载官方清单与差异块；缓存保存在程序目录 `game-profiles\client-diff\genshin\` 下，已校验分块可复用，旧客户端文件保留在转换备份中。
- 转换或游戏运行期间，启动、路径与服务器控件会自动禁用，避免并发修改。

### 🧭 版本检查（GameMaintenance）

“游戏参数”页上方的版本栏会同时显示 **安装配置版本**（`config.ini` 的 `game_version=`）与 **游戏脚本版本**（`YuanShen_Data` / `GenshinImpact_Data` 下的 `Persistent\ScriptVersion`）。两者不一致时，本地版本会提示“未知（版本不一致）”。

| 按钮 | 作用 |
|---|---|
| **刷新版本** | 只读查询官方国服与国际服分支当前版本号，对照本地版本给出“已是最新版本 / 官方已有新版本 / 官方未提供当前版本的构建资料”，并说明当前版本是否已提供国际服同版本转换资料。 |
| **本地校验** | 只读检查客户端可执行文件、`config.ini`、渠道映射（国服官服 1/1、B服 14/0、国际服 1/0）、版本一致性与数据目录。 |
| **修复游戏 / 更新游戏 / 预下载** | 本版仅保留按钮位置；点击会提示使用官方启动器。更新按钮仅在官方已有新版本时可点击。 |

- 版本检查完全只读：只查询元数据并读取本地文件，不修改任何游戏文件，也不代替官方启动器下载或修复客户端。
- 服务器切换卡片内的“区服转换资料（可选下载）”提供 **下载 / 更新资料** 按钮，用于下载并校验 B 服切换所需的官方运行库。
- `GameMaintenanceModule` 仍作为独立后端模块存在；后续若接入客户端下载或修复能力，可在同一模块边界内完成，不影响启动、画面与区服转换模块。

### ⬆️ 更新软件（AppUpdate）

| 场景 | 行为 |
|---|---|
| **手动检查** | 点击侧边栏底部、“设置”上方的 **更新软件**：读取 Git 仓库（`CrySand/Fluent.RRA.Air`）的最新发布版本，与当前运行版本比对；弹窗显示当前版本、Git 最新版本和检查结果。 |
| **有更新** | 当前版本低于 Git 最新版本时，弹窗提示发现新版本；主按钮 **前往更新** 打开 Git 仓库的最新发布页。 |
| **已是最新** | 当前版本等于或高于 Git 最新版本时提示已是最新；主按钮 **前往 Git 仓库** 打开仓库主页。 |
| **检查失败** | 网络或接口不可用时如实提示失败原因；仍可点击按钮打开 Git 仓库查看最新版本。 |
| **启动提醒** | 每次打开软件时自动检查一次；只有在 Git 有新版本时才弹出一次提醒，可直接 **前往更新** 或 **稍后再说**。关闭后本次使用期间不再提醒，没有常驻横幅或角标；需要时可随时手动检查。 |
| **只读、不自动安装** | 版本检查只读取 Git 仓库的版本信息，不下载、不安装、不改动游戏或软件文件；更新由你前往 Git 仓库手动下载。 |

- 版本号按数字逐段比较（例如 v0.10.0 高于 v0.9.9），不支持的标签会被忽略；Git 接口不可用时依次回退到标签列表和发布页跳转。
- 更新检查只访问公开的 `github.com` / `api.github.com` 版本信息；检查失败不会影响启动游戏、换服与画面设置。

### 💾 备份（Backup）与 🩺 诊断（Diagnostics）

- `BackupModule` 只读汇总 `backups\` 中的 `config.ini` 备份与 `game-profiles\client-diff\genshin\` 下的客户端转换备份；不改动备份内容。
- `AppLogBuffer` 线程安全地收集带时间戳的运行日志，自动裁剪到 128K 字符以内；界面只渲染其快照。
- **外观与语言**：主题（绯樱梦色浅色、星夜深色、跟随系统）、窗口材质（云母、云母 Alt、桌面亚克力）与三语切换均保持原样；版本说明在设置页直接查看。

## 🧱 模块架构 / Architecture

```text
WinUI 3 (MainWindow.xaml.cs / LocalizationService.cs)
        │  only UI + events
        ▼
AirCore (Fluent.RRA.Air.Core)
  ├─ Application/AirApplication.cs        组合根与门面
  ├─ Modules/Launch                       启动、结束、轮询与自然退出检测
  ├─ Modules/Display                      分辨率、窗口模式与启动参数
  ├─ Modules/ServerConversion             区服目录与转换编排
  ├─ Modules/GameInstallation             客户端识别、config.ini、本地版本
  ├─ Modules/GameMaintenance              只读版本检查（更新/修复扩展点）
  ├─ Modules/AppUpdate                    当前版本与 Git 最新版本比对
  ├─ Modules/Backup                       备份只读清单
  └─ Modules/Diagnostics                  线程安全日志缓冲
        │  ports & adapters
        ▼
HostIpcClient / MetaServiceClient / ChannelProfileService / GitHubUpdateClient / SettingsStore
        │
        ├─ AirHelper\ + native\ Host      进程启动、窗口参数、config.ini 渠道写入
        ├─ AirMetaService\                官方元数据、版本检查、客户端差异转换
        └─ game-profiles\                 随包资料清单基线
```

| 模块 | 职责 | 对其他模块的依赖 |
|---|---|---|
| **Launch** | Helper 会话生命周期、启动/停止、PID 与自然退出检测、事件上报 | 仅依赖 `IHostClientFactory`、客户端识别与日志端口 |
| **Display** | 窗口模式、分辨率预设、边界归一化、启动参数生成 | 仅依赖纯数据模型 |
| **ServerConversion** | 布局判断、官方客户端差异编排、渠道事务、进度上报 | 通过 `IClientConverter`、`IChannelProfileService`、`IHostClientFactory` 端口协作 |
| **GameInstallation** | 识别 `YuanShen.exe` / `GenshinImpact.exe`、读取 `config.ini` 与本地版本 | 无 |
| **GameMaintenance** | 版本检查编排与结果模型；预留更新/修复扩展点 | `IVersionCheckProvider` 与客户端识别 |
| **AppUpdate** | 读取 Git 仓库最新发布版本、与当前版本比较并给出仓库 / 发布页链接 | `IAppUpdateProvider`；只读公开接口 |
| **Backup** | 配置备份与转换备份的只读清单 | 无 |
| **Diagnostics** | 日志缓冲、时间戳与裁剪 | 无 |

## 🛠️ 从源码构建 / Build from Source

需要 Windows x64、Visual Studio C++ 工具链（MSVC v143+ 与 CMake）、.NET 10 SDK、Windows SDK `10.0.26100`，以及 NuGet 网络访问。

```powershell
# 1. 原生 Host（仅启动、窗口/分辨率参数与 config.ini 渠道）
cd native
.\build.cmd -Configuration Release

# 2. 管理员 Helper（自包含发布）
cd ..
dotnet publish AirHelper\Fluent.RRA.Air.Helper.csproj -c Release -r win-x64 --self-contained true `
  -p:DebugType=None -p:DebugSymbols=false -o AirHelper\publish\win-x64

# 3. 国际服客户端转换与版本检查组件（自包含单文件）
dotnet publish AirMetaService\Fluent.RRA.Air.MetaService.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false `
  -o AirMetaService\publish\win-x64

# 4. WinUI 3 GUI（自动带上 AirCore、Helper、Host、转换组件与资料清单）
dotnet build Fluent.RRA.Air.csproj -c Release -p:Platform=x64
```

产物位于 `bin\x64\Release\net10.0-windows10.0.26100.0\win-x64\`，整个目录可直接作为便携版运行（其中包含 `Fluent.RRA.Air.Core.dll`）。GUI 的 `Build` 目标已负责复制 Helper 与 MetaService 发布目录；`AirCore` 通过项目引用自动构建。

自检与版本检查：

```powershell
# 八个核心模块与组合根自检（256 项断言）
dotnet run --project tests\AirCore.SelfTest\AirCore.SelfTest.csproj -c Release

# MetaService 基础自检与版本
.\AirMetaService\publish\win-x64\Fluent.RRA.Air.MetaService.exe selftest
.\AirMetaService\publish\win-x64\Fluent.RRA.Air.MetaService.exe version

# 对本地游戏目录执行只读版本检查（JSON 输出）
.\AirMetaService\publish\win-x64\Fluent.RRA.Air.MetaService.exe version-check --game "D:\Genshin Impact" --json
```

> 区服资料清单来自公开下载源；开发时可通过环境变量 `RRA_AIR_GAME_PROFILE_URL` 指向自建的兼容清单进行测试。

## 📁 仓库结构 / Layout

| 路径 | 内容 |
|---|---|
| `App.xaml`、`MainWindow.xaml`、`MainWindow.xaml.cs` | WinUI 3 界面、主题色令牌与事件转发（不含业务编排） |
| `LocalizationService.cs` | 三语资源与运行时本地化 |
| `AirCore\` | 前后端分离的核心类库：模型、端口、设置、八个模块、基础设施适配器与组合根 `AirApplication` |
| `AirCore\Settings\` | 旧版字段兼容的 `LauncherSettings` 与 `SettingsStore` |
| `AirCore\Modules\` | Launch / Display / ServerConversion / GameInstallation / GameMaintenance / AppUpdate / Backup / Diagnostics |
| `tests\AirCore.SelfTest\` | 无外部测试框架依赖的模块自检（假 Host、假转换器、假区服资料、假版本提供器、假软件更新提供器） |
| `AirHelper\` | 按需管理员 Helper（命名管道服务） |
| `AirMetaService\` | 官方 Sophon 客户端差异转换、官方元数据与只读版本检查 |
| `native\` | 最小原生 Host：启动进程、窗口/分辨率参数、`config.ini` 渠道写入与备份 |
| `game-profiles\genshin\manifest.json` | 随包的区服与运行库资料清单基线 |
| `installer\Fluent.RRA.Air.iss` | Inno Setup 安装器脚本（同 AppId、按用户安装，不包含 HTML 自动打开逻辑） |
| `Assets\` | 字体、图标、主题背景与许可证文件 |
| `docs\` | 使用说明书、更新公告与截图素材 |

## 🔁 从 v0.1.x 升级 / Upgrade

- 程序目录中的 `Fluent.RRA.Air.settings.json` 保持原文件名、位置与 JSON 字段，旧分支别名 `cn-official-default` 会归一化为 `cn-official-official`。
- `backups\` 与 `game-profiles\client-diff\genshin\` 路径不变，历史备份与转换缓存继续可用。
- Helper 协议与原生 Host ABI 未变；`MetaService convert-client` 行为未变，新增 `version-check` 子命令。
- 新增的“更新软件”只做只读版本比较，不改变设置文件、备份、缓存或游戏文件格式。
- 安装器沿用同一 `AppId`（`6E7A1B8C-4D2F-4A7B-9C1D-2F8E5A6B7C9D`）、相同默认安装目录与 `UsePreviousAppDir=yes`，升级时静默覆盖程序文件，不清理用户设置、备份与转换缓存。

## 🧾 许可与致谢 / Credits

- 本项目源码采用 **MIT License**。
- 界面基于 **WinUI 3 / Windows App SDK 2.7.2** 与 **.NET 10**。
- 界面字体使用 **MiSans Regular**，等宽日志字体使用 **Cascadia Mono**；字体文件与相关许可说明位于 `Assets\Fonts\`。
- 游戏名称、区服清单与客户端下载内容归其各自权利人所有；本项目仅提供本地启动与客户端/渠道切换工具。

<p align="center"><sub>Fluent.RRA Air · 轻量启动与转服 · v0.2.3</sub></p>
