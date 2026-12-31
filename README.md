<p align="center">
  <img src="docs/assets/readme-banner.png" alt="Fluent.RRA Air — 轻量启动 · 三服切换 · 分辨率与窗口" width="100%">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/version-v0.1.1-38bdf8?style=flat-square" alt="Version v0.1.1">
  <img src="https://img.shields.io/badge/platform-Windows%2010%202004%2B%20%C2%B7%20x64-2563eb?style=flat-square&logo=windows11&logoColor=white" alt="Windows 10 2004+ x64">
  <img src="https://img.shields.io/badge/UI-WinUI%203%20%C2%B7%20Windows%20App%20SDK%202.7.2-6366f1?style=flat-square" alt="WinUI 3 · Windows App SDK 2.7.2">
  <img src="https://img.shields.io/badge/.NET-10%20self--contained-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 10 self-contained">
  <img src="https://img.shields.io/badge/languages-ZH%20%7C%20EN%20%7C%20JA-0ea5e9?style=flat-square" alt="简体中文 / English / 日本語">
  <img src="https://img.shields.io/badge/license-MIT-10b981?style=flat-square" alt="MIT">
</p>

## 📖 简介 / Introduction

**Fluent.RRA Air** 是面向 Windows 10/11 x64 的轻量原神桌面启动器，延续 **Fluent.RRA** 的界面语言与视觉风格。它只专注两件基础的事：**启动游戏**与**切换服务器**，并把窗口模式与游戏分辨率调整放在同一套清晰、克制的界面里。

它的两套独立美术主题是 **绯樱梦色 Sakura Reverie**（珍珠樱粉、淡紫薄雾、莓玫瑰与兰花紫）与 **星夜幻境 Starry Nocturne**（靛蓝暗部、群青到暮紫、极光青与薰衣草），支持简体中文、English 与 日本語。

**Fluent.RRA Air** is a lightweight Genshin Impact desktop launcher for Windows 10/11 x64, sharing the visual language of Fluent.RRA. It focuses on two essentials — **launching the game** and **switching servers** — plus window mode and resolution presets in one clean, restrained interface. Its two themes are **Sakura Reverie** and **Starry Nocturne**, with Chinese, English and Japanese UI.

> [!NOTE]
> 当前版本 **v0.1.1**。这是一个从零构建的独立应用与独立仓库，只包含启动、服务器切换、分辨率与窗口、以及外观语言设置。

## ✨ 亮点 / Highlights

| | 体验 | 说明 |
|---|---|---|
| 🚀 | **启动与运行** | 选择 `YuanShen.exe` 或 `GenshinImpact.exe` 后按需启动，实时显示运行状态、游戏 PID 与日志；可随时结束本次游戏会话。 |
| 🪟 | **分辨率与窗口** | 沿用游戏内设置，或选择窗口化、无边框窗口、全屏、独占全屏；可指定 1280×720 至 3840×2160 预设或自定义宽高，并在页面上直接预览启动参数。仅下次启动生效。 |
| 🔁 | **三服切换** | **官方服（国服）**、**B服（Bilibili）**、**国际服（Global）**，外加不修改 `config.ini` 的自动模式。国服官服与 B 服切换渠道配置；国际服通过官方客户端差异完成内容转换。 |
| 💾 | **有备份的修改** | `config.ini` 修改前先写入备份，失败回滚；国际服客户端转换在隔离目录逐文件校验后才提交，旧文件保留在本地转换备份中。 |
| 🎨 | **绯樱梦色 · 默认浅色** | 珍珠樱粉渐变到淡紫薄雾，原创飘瓣与光斑叠层；莓玫瑰主按钮、兰花紫强调与浅底深字日志。 |
| 🌌 | **星夜幻境 · 可选深色** | 靛蓝暗部、蓝紫至暮紫夜空与原创星幕；薰衣草主按钮、极光青强调与暖白文字，支持跟随系统。 |
| 🪟 | **现代 Fluent 界面** | WinUI 3 原生控件，云母 / 云母 Alt / 桌面亚克力材质，浅色、深色、跟随系统三种外观。 |
| 🌏 | **真正可用的三语界面** | 简体中文、English、日本語运行时切换并持久化；静态页面、下拉选项、动态状态、启动参数预览与版本说明同步更新。 |
| 🧱 | **克制的工程边界** | 普通权限 GUI、按需管理员 Helper、仅负责启动与渠道配置的原生 Host、独立的客户端转换组件各负其责。空闲不驻留 Helper，游戏结束后自动清理。 |

## 🖼️ 界面预览 / Gallery

以下画面取自真实的 **Fluent.RRA Air** 窗口（v0.1.0 实机截图，界面布局与 v0.1.1 一致，1280×720）。

### 🌸 绯樱梦色 · 默认浅色

| 🏠 主页 | 🎮 游戏参数 |
| :---: | :---: |
| ![主页：启动与运行状态](docs/assets/air-home-light.png) | ![游戏参数：客户端、服务器切换、分辨率与窗口](docs/assets/air-game-setup.png) |
| 启动、结束与运行日志集中在清透珍珠面板，空闲保持静默。 | 选择客户端路径，切换服务器，并设置窗口模式与游戏分辨率；启动参数实时预览。 |

| ⚙️ 设置 | 🌏 English Settings |
| :---: | :---: |
| ![设置：语言、外观、材质与版本说明](docs/assets/air-settings-light.png) | ![English settings](docs/assets/air-settings-english.png) |
| 三语、双主题与背景材质统一在一页。 | 运行时切换语言后，页面文案与下拉选项同步变化。 |

### 🌌 星夜幻境 · 深色模式

<p align="center"><img src="docs/assets/readme-banner-dark.png" alt="Starry Nocturne dark theme" width="100%"></p>

| 🌠 星幕主页 | 🌙 暮紫设置 |
| :---: | :---: |
| ![星夜深色主页](docs/assets/air-home-dark.png) | ![星夜深色设置](docs/assets/air-settings-dark.png) |
| 靛蓝到暮紫的夜空、星点与极光青按钮。 | 同一套语义色令牌驱动标准控件、下拉飞框与卡片。 |

## 🚀 快速开始 / Quick Start

从 **[Releases](https://github.com/CrySand/Fluent.RRA.Air/releases/latest)** 选择任一方式：

- **安装器（推荐）**：运行 `Fluent.RRA.Air-Setup-v0.1.1-win-x64.exe`，按用户安装到 `%LOCALAPPDATA%\Programs\Fluent.RRA.Air`，无需管理员权限；安装器启动时不会自动打开任何 HTML 或页面。
- **便携版**：下载 `Fluent.RRA.Air-v0.1.1-win-x64-portable.zip`，解压到可写目录后运行 `Fluent.RRA.Air.exe`。

> 使用说明书：[长图版](docs/assets/user-manual-v0.1.1.png) · [文字版](docs/UserManual-v0.1.1.md)

1. 首次启动进入 **游戏参数**，点击 **选择游戏路径**，选择国服 `YuanShen.exe` 或国际服 `GenshinImpact.exe`。
2. 应用会读取当前可执行文件与 `config.ini` 的渠道，并据此显示“当前生效”的服务器。
3. 在 **服务器切换** 选择目标区服，点击 **转换**。国服官服与 B 服的切换是配置写入，不检查游戏版本；B 服首次转换会下载并校验约 155 MiB 的官方运行库。国际服会按本地已安装版本读取官方 CN / Global 同版本清单并下载校验差异块，不再要求跟随当前官方主分支版本；如果官方尚未提供该版本，会在改动任何游戏文件前说明原因并停止。客户端体积较大，请预留足够磁盘空间与时间。
4. 在 **分辨率与窗口** 选择窗口模式；需要时打开 **指定游戏分辨率** 并选择预设或填写宽高。启动参数预览仅对下次启动生效。
5. 回到 **主页** 点击 **启动游戏**。首次启动会按需弹出 UAC 提示以启动管理员 Helper，请核对程序路径；游戏结束或点击 **结束游戏** 后 Helper 自动退出。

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

### 🚀 启动与运行

| 功能 | 用户能做什么 |
|---|---|
| **启动游戏** | 按当前保存的服务器与窗口/分辨率设置启动游戏；启动时按当前服务器写入或保持 `config.ini` 渠道。 |
| **结束游戏** | 结束本次由 Helper 启动的游戏进程，释放 Helper 与会话。 |
| **状态与日志** | 实时显示 Helper PID、游戏 PID、运行状态；启动失败、配置修改与备份路径均写入主页日志。 |
| **路径识别** | 选择可执行文件后自动识别国服/国际服入口，并读取 `config.ini` 的 `channel` / `sub_channel` / `cps` 摘要。 |

### 🪟 分辨率与窗口

| 选项 | 生成的启动参数（仅在勾选时附加） |
|---|---|
| 不调整（沿用游戏设置） | 不附加窗口模式参数 |
| 窗口化 | `-screen-fullscreen 0` |
| 无边框窗口 | `-popupwindow -screen-fullscreen 0` |
| 全屏 | `-screen-fullscreen 1` |
| 独占全屏 | `-window-mode exclusive -screen-fullscreen 1` |
| 指定游戏分辨率（启用后） | 追加 `-screen-width <宽度> -screen-height <高度>` |

预设包含 1280×720、1366×768、1600×900、1920×1080、2560×1440、3840×2160 与自定义。宽度允许 320–7680，高度允许 180–4320；也可以直接修改宽高数值，预设会自动切换为“自定义”。设置持久化保存，并在下一次启动时生效。

### 🔁 服务器切换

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

### 🎨 外观与语言

- **主题**：绯樱梦色浅色（默认）、星夜深色、跟随系统。
- **窗口材质**：云母、云母 Alt、桌面亚克力。
- **语言**：简体中文、English、日本語；切换后持久化并立即刷新静态与动态文案。
- **版本说明**：设置页内直接查看当前版本的更新内容。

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

# 3. 国际服客户端转换组件（自包含单文件）
dotnet publish AirMetaService\Fluent.RRA.Air.MetaService.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false `
  -o AirMetaService\publish\win-x64

# 4. WinUI 3 GUI（自动带上 Helper、Host、转换组件与资料清单）
dotnet build Fluent.RRA.Air.csproj -c Release -p:Platform=x64
```

产物位于 `bin\x64\Release\net10.0-windows10.0.26100.0\win-x64\`，整个目录可直接作为便携版运行。也可在发布 GUI 时加 `-p:PublishReadyToRun=false` 等常规发布参数；GUI 的 `Build` 目标已负责复制 Helper 与 MetaService 发布目录。

自检：

```powershell
# 转换组件基础自检
.\AirMetaService\publish\win-x64\Fluent.RRA.Air.MetaService.exe selftest
.\AirMetaService\publish\win-x64\Fluent.RRA.Air.MetaService.exe version

# 游戏区服资料清单
Get-Content .\game-profiles\genshin\manifest.json -TotalCount 12
```

> 区服资料清单来自公开下载源；开发时可通过环境变量 `RRA_AIR_GAME_PROFILE_URL` 指向自建的兼容清单进行测试。

## 📁 仓库结构 / Layout

| 路径 | 内容 |
|---|---|
| `App.xaml`、`MainWindow.xaml`、`MainWindow.xaml.cs` | WinUI 3 界面、主题色令牌与交互逻辑 |
| `LocalizationService.cs` | 三语资源与运行时本地化 |
| `LauncherSettings.cs` | 路径、服务器、窗口/分辨率与外观设置持久化 |
| `HostIpcClient.cs`、`HostNative.cs` | GUI 到 Helper 的 JSON-lines 管道与非托管 ABI |
| `GameProfileInstaller.cs`、`MetaServiceClient.cs` | 区服资料、B 服运行库事务与转换组件调用 |
| `AirHelper\` | 按需管理员 Helper（命名管道服务） |
| `AirMetaService\` | 官方 Sophon 客户端差异转换组件 |
| `native\` | 最小原生 Host：启动进程、窗口/分辨率参数、`config.ini` 渠道写入与备份 |
| `game-profiles\genshin\manifest.json` | 随包的区服与运行库资料清单基线 |
| `installer\Fluent.RRA.Air.iss` | Inno Setup 安装器脚本（按用户安装，不包含 HTML 自动打开逻辑） |
| `Assets\` | 字体、图标、主题背景与许可证文件 |
| `docs\assets\` | README 横幅与真实界面截图 |

## 🧾 许可与致谢 / Credits

- 本项目源码采用 **MIT License**。
- 界面基于 **WinUI 3 / Windows App SDK 2.7.2** 与 **.NET 10**。
- 界面字体使用 **MiSans Regular**，等宽日志字体使用 **Cascadia Mono**；字体文件与相关许可说明位于 `Assets\Fonts\`。
- 游戏名称、区服清单与客户端下载内容归其各自权利人所有；本项目仅提供本地启动与客户端/渠道切换工具。

<p align="center"><sub>Fluent.RRA Air · 轻量启动与转服 · v0.1.1</sub></p>
