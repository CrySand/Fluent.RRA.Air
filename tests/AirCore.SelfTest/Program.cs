using System.Net;
using System.Text;
using System.Text.Json;
using Fluent.RRA.Air.Core.Abstractions;
using Fluent.RRA.Air.Core.Application;
using Fluent.RRA.Air.Core.Infrastructure.Updates;
using Fluent.RRA.Air.Core.Models;
using Fluent.RRA.Air.Core.Modules.AppUpdate;
using Fluent.RRA.Air.Core.Modules.Backup;
using Fluent.RRA.Air.Core.Modules.Diagnostics;
using Fluent.RRA.Air.Core.Modules.Display;
using Fluent.RRA.Air.Core.Modules.GameInstallation;
using Fluent.RRA.Air.Core.Modules.GameMaintenance;
using Fluent.RRA.Air.Core.Modules.Launch;
using Fluent.RRA.Air.Core.Modules.ServerConversion;
using Fluent.RRA.Air.Core.Settings;

namespace Fluent.RRA.Air.Core.SelfTest;

internal static class Program
{
    private static int passed;
    private static readonly List<string> failures = [];

    private static void Check(bool condition, string name)
    {
        if (condition)
        {
            passed++;
            Console.WriteLine("PASS " + name);
        }
        else
        {
            failures.Add(name);
            Console.WriteLine("FAIL " + name);
        }
    }

    private static void Equal<T>(T expected, T actual, string name)
    {
        bool ok = EqualityComparer<T>.Default.Equals(expected, actual);
        if (!ok) name += $" (expected={expected}, actual={actual})";
        Check(ok, name);
    }

    private static void SequenceEqual(string[] expected, string[] actual, string name)
    {
        bool ok = expected.SequenceEqual(actual);
        if (!ok) name += $" (expected=[{string.Join(", ", expected)}], actual=[{string.Join(", ", actual)}])";
        Check(ok, name);
    }

    private static void Contains(string needle, string? haystack, string name)
    {
        bool ok = haystack is not null && haystack.Contains(needle, StringComparison.Ordinal);
        if (!ok) name += $" (needle=\"{needle}\", actual=\"{haystack}\")";
        Check(ok, name);
    }

    private static async Task<Exception?> CatchAsync(Func<Task> action)
    {
        try { await action(); return null; }
        catch (Exception ex) { return ex; }
    }

    private static async Task<int> Main()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "selftest-work-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Equal("0.2.3", AirVersion.Current, "AirVersion.Current is 0.2.3");
            TestDisplay();
            TestSettings(root);
            TestInstallation(root);
            await TestLaunch(root);
            await TestServerConversion(root);
            await TestVersionCheck(root);
            await TestAppUpdate();
            TestBackupAndLog(root);
            await TestApplication(root);
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }

        Console.WriteLine();
        Console.WriteLine($"Summary: passed={passed}, failed={failures.Count}");
        if (failures.Count > 0)
        {
            Console.WriteLine("Failed checks:");
            foreach (string failure in failures) Console.WriteLine(" - " + failure);
            return 1;
        }
        Console.WriteLine("AirCore selftest passed.");
        return 0;
    }

    private static void TestDisplay()
    {
        var display = new DisplayModule();
        Equal(5, display.WindowModes.Count, "Display has five window modes");
        Equal(7, display.Presets.Count, "Display has six presets plus custom");

        DisplayProfile Profile(int mode, bool overrideResolution = false, double width = 1920, double height = 1080) =>
            new(mode, overrideResolution, width, height);

        SequenceEqual([], display.BuildArguments(Profile(0)), "Keep mode has no arguments");
        SequenceEqual(["-screen-fullscreen 0"], display.BuildArguments(Profile(1)), "Windowed arguments");
        SequenceEqual(["-popupwindow", "-screen-fullscreen 0"], display.BuildArguments(Profile(2)), "Borderless arguments");
        SequenceEqual(["-screen-fullscreen 1"], display.BuildArguments(Profile(3)), "Fullscreen arguments");
        SequenceEqual(["-window-mode exclusive", "-screen-fullscreen 1"], display.BuildArguments(Profile(4)), "Exclusive fullscreen arguments");
        SequenceEqual(
            ["-screen-fullscreen 0", "-screen-width 1920", "-screen-height 1080"],
            display.BuildArguments(Profile(1, true)),
            "Windowed with override resolution arguments");
        SequenceEqual(
            ["-screen-width 1280", "-screen-height 720"],
            display.BuildArguments(Profile(0, true, 1280, 720)),
            "Keep window mode with override resolution only");

        var clamped = display.Normalize(Profile(99, true, 99999, 50));
        Equal(4, clamped.WindowMode, "Window mode clamps to exclusive fullscreen");
        Equal(7680d, clamped.Width, "Width clamps to 7680");
        Equal(180d, clamped.Height, "Height clamps to 180");

        var nonFinite = display.Normalize(Profile(-5, false, double.NaN, double.PositiveInfinity));
        Equal(0, nonFinite.WindowMode, "Negative window mode clamps to keep");
        Equal(1920d, nonFinite.Width, "NaN width falls back to 1920");
        Equal(1080d, nonFinite.Height, "Infinite height falls back to 1080");

        Equal(3, display.MatchingPresetIndex(Profile(0, true, 1920, 1080)), "1920x1080 matches preset index 3");
        Equal(6, display.MatchingPresetIndex(Profile(0, true, 1000, 700)), "Unknown resolution matches custom preset");

        var settings = new LauncherSettings { WindowMode = 2, OverrideResolution = true, Width = 2560, Height = 1440 };
        var fromSettings = display.FromSettings(settings);
        Equal(2, fromSettings.WindowMode, "FromSettings copies window mode");
        Equal(2560d, fromSettings.Width, "FromSettings copies width");

        display.ApplyToSettings(Profile(4, true, 3840, 2160), settings);
        Equal(4, settings.WindowMode, "ApplyToSettings writes window mode");
        Equal(3840d, settings.Width, "ApplyToSettings writes width");
        Equal(2160d, settings.Height, "ApplyToSettings writes height");
    }

    private static void TestSettings(string root)
    {
        string legacyPath = Path.Combine(root, "legacy-settings.json");
        File.WriteAllText(legacyPath, """
        {
          "GamePath": "D:\\Genshin Impact\\YuanShen.exe",
          "ServerIndex": 1,
          "ServerBranch": "cn-official-default",
          "Language": "ja-JP",
          "BackdropMaterial": "acrylic",
          "AppearanceMode": "dark",
          "WindowMode": 2,
          "OverrideResolution": true,
          "Width": 1600,
          "Height": 900
        }
        """);

        var store = new SettingsStore(legacyPath);
        var loaded = store.Load(out string? warning);
        Check(warning is null, "Legacy settings load without warning");
        Equal(@"D:\Genshin Impact\YuanShen.exe", loaded.GamePath, "Legacy settings keep game path");
        Equal("cn-official-official", loaded.ServerBranch, "Legacy branch cn-official-default is normalized");
        Equal("ja-JP", loaded.Language, "Legacy settings keep language");
        Equal("acrylic", loaded.BackdropMaterial, "Legacy settings keep material");
        Equal("dark", loaded.AppearanceMode, "Legacy settings keep appearance");
        Equal(2, loaded.WindowMode, "Legacy settings keep window mode");
        Check(loaded.OverrideResolution, "Legacy settings keep override flag");
        Equal(1600d, loaded.Width, "Legacy settings keep width");
        Equal(900d, loaded.Height, "Legacy settings keep height");

        string missingPath = Path.Combine(root, "no-settings.json");
        var fallback = new SettingsStore(missingPath).Load(out string? missingWarning);
        Check(missingWarning is null, "Missing settings file has no warning");
        Equal("cn-official-official", fallback.ServerBranch, "Missing settings uses default branch");
        Equal(1920d, fallback.Width, "Missing settings uses default width");

        string brokenPath = Path.Combine(root, "broken-settings.json");
        File.WriteAllText(brokenPath, "{ not valid json");
        new SettingsStore(brokenPath).Load(out string? brokenWarning);
        Contains("读取设置失败", brokenWarning, "Corrupt settings file reports a warning");

        var normalized = new LauncherSettings
        {
            GamePath = "  C:\\Game\\YuanShen.exe  ",
            ServerIndex = 99,
            WindowMode = -3,
            Width = 10,
            Height = 99999,
            Language = "fr-FR",
            BackdropMaterial = "glass",
            AppearanceMode = "neon",
            ServerBranch = " ",
        };
        normalized.Normalize();
        Equal(@"C:\Game\YuanShen.exe", normalized.GamePath, "Normalize trims game path");
        Equal(3, normalized.ServerIndex, "Normalize clamps server index");
        Equal(0, normalized.WindowMode, "Normalize clamps window mode");
        Equal(320d, normalized.Width, "Normalize clamps width low");
        Equal(4320d, normalized.Height, "Normalize clamps height high");
        Equal("zh-CN", normalized.Language, "Normalize falls back to Chinese");
        Equal("mica", normalized.BackdropMaterial, "Normalize falls back to mica");
        Equal("light", normalized.AppearanceMode, "Normalize falls back to light");
        Equal("global-official-default", normalized.ServerBranch, "Blank branch derives from server index 3");

        string savedPath = Path.Combine(root, "saved-settings.json");
        var saveStore = new SettingsStore(savedPath);
        var toSave = new LauncherSettings
        {
            GamePath = "E:\\Game\\GenshinImpact.exe",
            ServerIndex = 3,
            ServerBranch = "global-official-default",
            Language = "en-US",
            BackdropMaterial = "micaAlt",
            AppearanceMode = "system",
            WindowMode = 4,
            OverrideResolution = true,
            Width = 3840,
            Height = 2160,
        };
        saveStore.Save(toSave, out string? saveWarning);
        Check(saveWarning is null && File.Exists(savedPath), "Settings save writes file without warning");
        var reloaded = new SettingsStore(savedPath).Load(out _);
        Equal("E:\\Game\\GenshinImpact.exe", reloaded.GamePath, "Saved settings round-trip game path");
        Equal("global-official-default", reloaded.ServerBranch, "Saved settings round-trip branch");
        Equal(4, reloaded.WindowMode, "Saved settings round-trip window mode");
        Equal(3840d, reloaded.Width, "Saved settings round-trip width");
        Equal(2160d, reloaded.Height, "Saved settings round-trip height");
    }

    private static string CreateCnClient(string root, string name, string channel = "1", string subChannel = "1", string cps = "mihoyo", string? version = "7.2.0")
    {
        string dir = Path.Combine(root, name);
        Directory.CreateDirectory(dir);
        Directory.CreateDirectory(Path.Combine(dir, "YuanShen_Data"));
        File.WriteAllText(Path.Combine(dir, "YuanShen.exe"), "");
        var config = new List<string> { "[General]", $"channel={channel}", $"sub_channel={subChannel}", $"cps={cps}" };
        if (version is not null) config.Add("game_version=" + version);
        File.WriteAllText(Path.Combine(dir, "config.ini"), string.Join("\r\n", config) + "\r\n");
        return dir;
    }

    private static string CreateGlobalClient(string root, string name, string? version = "7.2.0")
    {
        string dir = Path.Combine(root, name);
        Directory.CreateDirectory(dir);
        Directory.CreateDirectory(Path.Combine(dir, "GenshinImpact_Data"));
        File.WriteAllText(Path.Combine(dir, "GenshinImpact.exe"), "");
        File.WriteAllText(Path.Combine(dir, "config.ini"),
            "[General]\r\nchannel=1\r\nsub_channel=0\r\ncps=mihoyo\r\n" + (version is null ? "" : "game_version=" + version + "\r\n"));
        return dir;
    }

    private static void TestInstallation(string root)
    {
        var installation = new GameInstallationModule();

        string cnDir = CreateCnClient(root, "install-cn", "1", "1", "mihoyo", "7.2.0");
        var cn = installation.Inspect(Path.Combine(cnDir, "YuanShen.exe"));
        Check(cn is not null, "Official CN client is recognized");
        Equal(GameClientKind.OfficialChina, cn!.ClientKind, "CN channel 1 is Official CN");
        Equal(ServerKind.OfficialChina, cn.EffectiveServer, "CN effective server is OfficialChina");
        Equal("7.2.0", cn.InstalledVersion, "CN version is read from config.ini");
        Equal("1", cn.Channel, "CN channel is read");
        Equal("1", cn.SubChannel, "CN sub_channel is read");
        Equal("mihoyo", cn.Cps, "CN cps is read");
        Check(cn.HasCnLayout && cn.HasConfig && !cn.HasGlobalLayout, "CN layout and config are reported");

        string biliDir = CreateCnClient(root, "install-bili", "14", "0", "bilibili", "7.2.0");
        var bili = installation.Inspect(Path.Combine(biliDir, "YuanShen.exe"));
        Check(bili is not null, "Bilibili client is recognized");
        Equal(GameClientKind.BilibiliChina, bili!.ClientKind, "CN channel 14 is Bilibili");
        Equal(ServerKind.BilibiliChina, bili.EffectiveServer, "Bilibili effective server");
        Contains("channel=14", installation.FormatChannelSummary(bili), "Channel summary includes channel");

        string globalDir = CreateGlobalClient(root, "install-global");
        var global = installation.Inspect(Path.Combine(globalDir, "GenshinImpact.exe"));
        Check(global is not null, "Global client is recognized");
        Equal(GameClientKind.Global, global!.ClientKind, "GenshinImpact.exe is Global");
        Equal(ServerKind.Global, global.EffectiveServer, "Global effective server");
        Check(global.HasGlobalLayout && !global.HasCnLayout, "Global layout is reported");

        Check(!installation.IsSupportedExecutable(Path.Combine(cnDir, "config.ini")), "config.ini is not a supported executable");
        Check(!installation.IsSupportedExecutable(Path.Combine(root, "missing.exe")), "Missing executable is not supported");
        Check(installation.Inspect(Path.Combine(root, "missing.exe")) is null, "Missing client inspect returns null");

        string fallbackDir = Path.Combine(root, "install-scriptver");
        Directory.CreateDirectory(Path.Combine(fallbackDir, "YuanShen_Data", "Persistent"));
        File.WriteAllText(Path.Combine(fallbackDir, "YuanShen.exe"), "");
        File.WriteAllText(Path.Combine(fallbackDir, "YuanShen_Data", "Persistent", "ScriptVersion"), "7.3.0\r\n");
        Equal("7.3.0", installation.ReadInstalledVersion(fallbackDir), "Version falls back to ScriptVersion when config.ini is absent");

        string configWithoutVersion = Path.Combine(root, "install-config-noversion");
        Directory.CreateDirectory(Path.Combine(configWithoutVersion, "YuanShen_Data", "Persistent"));
        File.WriteAllText(Path.Combine(configWithoutVersion, "YuanShen.exe"), "");
        File.WriteAllText(Path.Combine(configWithoutVersion, "config.ini"), "[General]\r\nchannel=1\r\nsub_channel=1\r\ncps=mihoyo\r\n");
        File.WriteAllText(Path.Combine(configWithoutVersion, "YuanShen_Data", "Persistent", "ScriptVersion"), "7.4.0\n");
        Equal("7.4.0", installation.ReadInstalledVersion(configWithoutVersion), "Version falls back to ScriptVersion when config.ini lacks game_version");

        string noVersion = Path.Combine(root, "install-noversion");
        Directory.CreateDirectory(noVersion);
        File.WriteAllText(Path.Combine(noVersion, "YuanShen.exe"), "");
        var noVersionEx = RecordExceptionSync(() => installation.ReadInstalledVersion(noVersion));
        Check(noVersionEx is InvalidDataException, "Missing version markers raise InvalidDataException");
        var infoNoVersion = installation.Inspect(Path.Combine(noVersion, "YuanShen.exe"));
        Check(infoNoVersion is not null && infoNoVersion.InstalledVersion is null, "Inspect tolerates missing installed version");

        var cnIdentity = installation.ReadVersionIdentity(Path.Combine(cnDir, "YuanShen.exe"));
        Equal("7.2.0", cnIdentity.ConfigVersion, "Version identity reads config version");
        Equal("7.2.0", cnIdentity.EffectiveVersion, "Version identity uses config version when ScriptVersion is absent");
        Check(cnIdentity.ConfigValid && cnIdentity.Consistent, "Version identity without ScriptVersion is valid and consistent");

        string conflictDir = Path.Combine(root, "install-version-conflict");
        Directory.CreateDirectory(Path.Combine(conflictDir, "YuanShen_Data", "Persistent"));
        File.WriteAllText(Path.Combine(conflictDir, "YuanShen.exe"), "");
        File.WriteAllText(Path.Combine(conflictDir, "config.ini"), "[General]\r\nchannel=1\r\nsub_channel=1\r\ncps=mihoyo\r\ngame_version=7.2.0\r\n");
        File.WriteAllText(Path.Combine(conflictDir, "YuanShen_Data", "Persistent", "ScriptVersion"), "7.3.0");
        var conflictIdentity = installation.ReadVersionIdentity(Path.Combine(conflictDir, "YuanShen.exe"));
        Check(conflictIdentity.ConfigValid && conflictIdentity.ScriptValid && !conflictIdentity.Consistent, "Version identity detects config/ScriptVersion mismatch");
        Check(conflictIdentity.EffectiveVersion is null, "Version identity hides effective version on mismatch");
    }

    private static Exception? RecordExceptionSync(Action action)
    {
        try { action(); return null; }
        catch (Exception ex) { return ex; }
    }

    private static async Task TestLaunch(string root)
    {
        var installation = new GameInstallationModule();
        string cnDir = Path.Combine(root, "launch-cn");
        Directory.CreateDirectory(cnDir);
        string exe = Path.Combine(cnDir, "YuanShen.exe");
        File.WriteAllText(exe, "");

        var factory = new FakeHostFactory();
        var log = new AppLogBuffer();
        await using var module = new GameLaunchModule(factory, installation, log, TimeSpan.FromMilliseconds(25));

        var invalid = await module.LaunchAsync(new LaunchRequest(Path.Combine(root, "nope.exe"), ServerKind.Auto, WindowMode.Keep, false, 1920, 1080));
        Equal(LaunchResultCode.InvalidPath, invalid.Code, "Invalid path returns InvalidPath");
        Equal(0, factory.Created.Count, "Invalid path does not create a Helper client");

        var ok = await module.LaunchAsync(new LaunchRequest(exe, ServerKind.BilibiliChina, WindowMode.Borderless, true, 1600, 900));
        Check(ok.Success, "Launch succeeds with healthy fake Host");
        Check(module.IsRunning, "Launch marks module running");
        Equal(4242, module.HelperProcessId, "Launch exposes Helper PID");
        Equal(1234, module.GameProcessId, "Launch reads initial game PID");
        Equal(1, factory.Created.Count, "Launch creates exactly one Helper client");
        var host = factory.Created[0];
        Check(host.StartHelperCalled, "Launch starts Helper");
        var start = host.Sent.FirstOrDefault(s => s.Command == "start");
        Check(start.Command == "start", "Launch sends start command");
        Contains("\"serverKind\":2", start.PayloadJson, "start payload carries serverKind");
        Contains("\"windowMode\":2", start.PayloadJson, "start payload carries windowMode");
        Contains("\"width\":1600", start.PayloadJson, "start payload carries width");
        Contains("\"height\":900", start.PayloadJson, "start payload carries height");
        Contains("\"overrideResolution\":true", start.PayloadJson, "start payload carries overrideResolution");
        Contains("YuanShen.exe", start.PayloadJson, "start payload carries gamePath");

        bool ended = false;
        module.SessionEnded += () => ended = true;
        await module.StopAsync(true, "测试结束");
        Check(!module.IsRunning, "Stop marks module not running");
        Check(host.ShutdownCalled, "Stop shuts down Helper client");
        Check(host.Sent.Any(s => s.Command == "stop"), "Stop sends stop command");
        Equal(0, module.HelperProcessId, "Stop clears Helper PID");
        Equal(0, module.GameProcessId, "Stop clears game PID");
        Check(ended, "Stop raises SessionEnded");

        // A fresh module can launch again and detect natural exit.
        await using var module2 = new GameLaunchModule(factory, installation, log, TimeSpan.FromMilliseconds(25));
        var ok2 = await module2.LaunchAsync(new LaunchRequest(exe, ServerKind.OfficialChina, WindowMode.Keep, false, 1920, 1080));
        Check(ok2.Success && module2.IsRunning, "Module can launch again after a previous session");
        var endedTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        module2.SessionEnded += () => endedTcs.TrySetResult(true);
        var host2Ref = factory.Created[^1];
        host2Ref.ProcessAlive = false;
        var completed = await Task.WhenAny(endedTcs.Task, Task.Delay(4000));
        Check(completed == endedTcs.Task && endedTcs.Task.Result, "Natural game exit is detected by poll loop");
        Check(!module2.IsRunning, "Natural exit marks module not running");
        Check(host2Ref.ShutdownCalled, "Natural exit shuts down Helper client");

        // Host start failure path.
        var failFactory = new FakeHostFactory { Configure = h => h.StartResult = 4 };
        await using var module3 = new GameLaunchModule(failFactory, installation, log, TimeSpan.FromMilliseconds(25));
        var failed = await module3.LaunchAsync(new LaunchRequest(exe, ServerKind.Global, WindowMode.Keep, false, 1920, 1080));
        Equal(LaunchResultCode.HostStartFailed, failed.Code, "Host error result maps to HostStartFailed");
        Equal(4, failed.HostResult, "Host error result code propagates");
        Contains("不匹配", failed.Message, "Host result 4 has a friendly message");
        Check(!module3.IsRunning, "Host failure leaves module not running");
        Check(failFactory.Created.Count == 1 && failFactory.Created[0].ShutdownCalled, "Host failure cleans up Helper client");

        // Helper connection failure path.
        var throwFactory = new FakeHostFactory { Configure = h => h.StartHelperThrows = true };
        await using var module4 = new GameLaunchModule(throwFactory, installation, log, TimeSpan.FromMilliseconds(25));
        var helperFailed = await module4.LaunchAsync(new LaunchRequest(exe, ServerKind.OfficialChina, WindowMode.Keep, false, 1920, 1080));
        Equal(LaunchResultCode.HelperStartFailed, helperFailed.Code, "Helper start exception maps to HelperStartFailed");
        Check(throwFactory.Created[0].ShutdownCalled, "Helper start failure still disposes client");
        Check(!module4.IsRunning, "Helper start failure leaves module not running");

        // Busy guard.
        var busyFactory = new FakeHostFactory();
        await using var module5 = new GameLaunchModule(busyFactory, installation, log, TimeSpan.FromMilliseconds(300));
        var first = await module5.LaunchAsync(new LaunchRequest(exe, ServerKind.OfficialChina, WindowMode.Keep, false, 1920, 1080));
        Check(first.Success, "Busy-guard test first launch succeeds");
        var second = await module5.LaunchAsync(new LaunchRequest(exe, ServerKind.OfficialChina, WindowMode.Keep, false, 1920, 1080));
        Equal(LaunchResultCode.Busy, second.Code, "Second launch while running returns Busy");
        Equal(1, busyFactory.Created.Count, "Busy guard does not create another Helper client");
        await module5.StopAsync(true, "清理");
    }

    private static async Task TestServerConversion(string root)
    {
        var installation = new GameInstallationModule();
        string cnDir = CreateCnClient(root, "convert-cn");
        string cnExe = Path.Combine(cnDir, "YuanShen.exe");
        string globalDir = CreateGlobalClient(root, "convert-global");
        string globalExe = Path.Combine(globalDir, "GenshinImpact.exe");

        // Auto mode: no side effects.
        {
            var hostFactory = new FakeHostFactory();
            var converter = new FakeConverter();
            var profiles = new FakeProfileService();
            var log = new AppLogBuffer();
            var module = new ServerConversionModule(hostFactory, converter, profiles, installation, log);
            var result = await module.ConvertAsync(new ServerConversionRequest(cnExe, ServerKind.Auto, "auto"));
            Check(result.Success && result.TargetServer == ServerKind.Auto, "Auto mode succeeds without conversion");
            Equal(0, hostFactory.Created.Count, "Auto mode does not create Helper client");
            Equal(0, converter.Calls, "Auto mode does not call client converter");
            Equal(0, profiles.PrepareCalls, "Auto mode does not prepare channel profile");
            Contains("保持 config.ini 渠道不变", result.Message, "Auto mode reports unchanged channel");
        }

        // Official CN -> Bilibili: channel payload transaction only.
        {
            var hostFactory = new FakeHostFactory();
            var converter = new FakeConverter();
            var profiles = new FakeProfileService();
            var log = new AppLogBuffer();
            var module = new ServerConversionModule(hostFactory, converter, profiles, installation, log);
            var progress = new List<ServerConversionProgress>();
            var result = await module.ConvertAsync(
                new ServerConversionRequest(cnExe, ServerKind.BilibiliChina, "cn-bilibili-default"),
                new InlineProgress<ServerConversionProgress>(progress.Add));
            Check(result.Success, "Bilibili conversion succeeds");
            Equal(Path.Combine(cnDir, "YuanShen.exe"), result.TargetExecutablePath, "Bilibili conversion keeps YuanShen.exe");
            Equal(0, converter.Calls, "Bilibili conversion does not call official diff converter");
            Equal(1, profiles.PrepareCalls, "Bilibili conversion prepares channel payload once");
            Equal(ServerKind.BilibiliChina, profiles.LastPrepareTarget, "Bilibili conversion prepares target Bilibili");
            Equal(cnDir, profiles.LastGameDirectory, "Bilibili conversion prepares in game directory");
            Equal(1, profiles.CommitCalls, "Bilibili conversion commits channel payload");
            Equal(0, profiles.RollbackCalls, "Bilibili conversion does not roll back on success");
            Equal(1, hostFactory.Created.Count, "Bilibili conversion creates one Helper client");
            var host = hostFactory.Created[0];
            Check(host.ShutdownCalled, "Bilibili conversion shuts down Helper client");
            var send = host.Sent.FirstOrDefault(s => s.Command == "convert-server");
            Check(send.Command == "convert-server", "Bilibili conversion sends convert-server");
            Contains("\"serverKind\":2", send.PayloadJson, "convert-server payload carries serverKind 2");
            Check(progress.Any(p => p.Stage == ServerConversionStage.InstallingChannel), "Progress reports InstallingChannel");
            Check(progress.Any(p => p.Stage == ServerConversionStage.WritingConfig), "Progress reports WritingConfig");
            Check(progress.Any(p => p.Stage == ServerConversionStage.Completed && p.Percent == 100), "Progress reports Completed at 100");
        }

        // Global unavailable -> fails before any client or host work.
        {
            var hostFactory = new FakeHostFactory();
            var converter = new FakeConverter();
            var profiles = new FakeProfileService
            {
                Status = new ChannelProfileStatus("r1", "1.0", "ready", 0, true, false, "官方差异资料尚未发布"),
            };
            var log = new AppLogBuffer();
            var module = new ServerConversionModule(hostFactory, converter, profiles, installation, log);
            var result = await module.ConvertAsync(new ServerConversionRequest(cnExe, ServerKind.Global, "global-official-default"));
            Check(result.Outcome == ServerConversionOutcome.Failed, "Unavailable Global conversion fails");
            Contains("未执行：官方差异资料尚未发布", result.Message, "Unavailable Global conversion explains reason");
            Equal(0, converter.Calls, "Unavailable Global conversion does not call converter");
            Equal(0, hostFactory.Created.Count, "Unavailable Global conversion does not create Helper client");
            Equal(0, profiles.PrepareCalls, "Unavailable Global conversion does not prepare channel payload");
        }

        // CN -> Global: official diff converter then channel write + commit.
        {
            var hostFactory = new FakeHostFactory();
            var converter = new FakeConverter { SimulateFiles = true };
            var profiles = new FakeProfileService();
            var log = new AppLogBuffer();
            var module = new ServerConversionModule(hostFactory, converter, profiles, installation, log);
            var progress = new List<ServerConversionProgress>();
            var result = await module.ConvertAsync(
                new ServerConversionRequest(cnExe, ServerKind.Global, "global-official-default"),
                new InlineProgress<ServerConversionProgress>(progress.Add));
            Check(result.Success, "CN to Global conversion succeeds");
            Equal(1, converter.Calls, "CN to Global calls diff converter once");
            Equal("cn-to-os", converter.LastDirection, "CN to Global uses cn-to-os");
            Check(converter.LastSource!.EndsWith("YuanShen.exe", StringComparison.OrdinalIgnoreCase), "CN to Global converts from YuanShen.exe");
            Equal(Path.Combine(cnDir, "GenshinImpact.exe"), result.TargetExecutablePath, "CN to Global targets GenshinImpact.exe");
            Equal(1, profiles.PrepareCalls, "CN to Global prepares Global channel payload");
            Equal(ServerKind.Global, profiles.LastPrepareTarget, "CN to Global prepare target is Global");
            Equal(1, profiles.CommitCalls, "CN to Global commits channel payload");
            Equal(0, profiles.RollbackCalls, "CN to Global does not roll back on success");
            Check(progress.Any(p => p.Stage == ServerConversionStage.ConvertingClient), "CN to Global progress reports ConvertingClient");
            Check(progress.Any(p => p.Message.Contains("差异块：1 / 2")), "CN to Global progress maps converter chunk lines");
            var host = hostFactory.Created[0];
            Contains("\"serverKind\":3", host.Sent.First(s => s.Command == "convert-server").PayloadJson, "CN to Global host payload carries serverKind 3");
            Check(host.ShutdownCalled, "CN to Global shuts down Helper client");
        }

        // Global -> CN (official): os-to-cn diff then Official CN channel.
        {
            var hostFactory = new FakeHostFactory();
            var converter = new FakeConverter { SimulateFiles = true };
            var profiles = new FakeProfileService();
            var log = new AppLogBuffer();
            var module = new ServerConversionModule(hostFactory, converter, profiles, installation, log);
            var result = await module.ConvertAsync(new ServerConversionRequest(globalExe, ServerKind.OfficialChina, "cn-official-official"));
            Check(result.Success, "Global to Official CN conversion succeeds");
            Equal("os-to-cn", converter.LastDirection, "Global to Official CN uses os-to-cn");
            Check(converter.LastSource!.EndsWith("GenshinImpact.exe", StringComparison.OrdinalIgnoreCase), "Global to Official CN converts from GenshinImpact.exe");
            Equal(Path.Combine(globalDir, "YuanShen.exe"), result.TargetExecutablePath, "Global to Official CN targets YuanShen.exe");
            Equal(ServerKind.OfficialChina, profiles.LastPrepareTarget, "Global to Official CN prepare target is OfficialChina");
            Equal(1, profiles.CommitCalls, "Global to Official CN commits channel payload");
        }

        // Host failure during channel write -> rollback, no commit, failure result.
        {
            var hostFactory = new FakeHostFactory { Configure = h => h.ConvertResult = 5 };
            var converter = new FakeConverter();
            var profiles = new FakeProfileService();
            var log = new AppLogBuffer();
            var module = new ServerConversionModule(hostFactory, converter, profiles, installation, log);
            var result = await module.ConvertAsync(new ServerConversionRequest(cnExe, ServerKind.BilibiliChina, "cn-bilibili-default"));
            Equal(ServerConversionOutcome.Failed, result.Outcome, "Host failure returns Failed outcome");
            Contains("config.ini 读取、备份或写入失败", result.Message, "Host failure message explains config failure");
            Equal(1, profiles.PrepareCalls, "Host failure prepared channel payload first");
            Equal(0, profiles.CommitCalls, "Host failure does not commit channel payload");
            Equal(1, profiles.RollbackCalls, "Host failure rolls back channel payload");
            Check(profiles.LastRolledBack is not null, "Host failure rolls back the prepared change");
            Check(hostFactory.Created.Count == 1 && hostFactory.Created[0].ShutdownCalled, "Host failure shuts down Helper client");
        }

        // Converter cancellation -> Cancelled, no host, no channel payload.
        {
            var hostFactory = new FakeHostFactory();
            var converter = new FakeConverter { Throw = new OperationCanceledException() };
            var profiles = new FakeProfileService();
            var log = new AppLogBuffer();
            var module = new ServerConversionModule(hostFactory, converter, profiles, installation, log);
            var result = await module.ConvertAsync(new ServerConversionRequest(cnExe, ServerKind.Global, "global-official-default"));
            Check(result.Cancelled, "Converter cancellation returns Cancelled outcome");
            Equal(0, hostFactory.Created.Count, "Converter cancellation does not create Helper client");
            Equal(0, profiles.PrepareCalls, "Converter cancellation does not prepare channel payload");
            Equal(0, profiles.CommitCalls, "Converter cancellation does not commit channel payload");
        }

        // Converter non-cancel failure -> Failed with error.
        {
            var hostFactory = new FakeHostFactory();
            var converter = new FakeConverter { Throw = new InvalidOperationException("模拟差异转换失败") };
            var profiles = new FakeProfileService();
            var log = new AppLogBuffer();
            var module = new ServerConversionModule(hostFactory, converter, profiles, installation, log);
            var result = await module.ConvertAsync(new ServerConversionRequest(cnExe, ServerKind.Global, "global-official-default"));
            Equal(ServerConversionOutcome.Failed, result.Outcome, "Converter failure returns Failed outcome");
            Contains("模拟差异转换失败", result.Message, "Converter failure message is surfaced");
            Equal(0, hostFactory.Created.Count, "Converter failure does not create Helper client");
        }

        // Invalid path -> Failed before any work.
        {
            var hostFactory = new FakeHostFactory();
            var converter = new FakeConverter();
            var profiles = new FakeProfileService();
            var log = new AppLogBuffer();
            var module = new ServerConversionModule(hostFactory, converter, profiles, installation, log);
            var result = await module.ConvertAsync(new ServerConversionRequest(Path.Combine(root, "missing.exe"), ServerKind.BilibiliChina, "cn-bilibili-default"));
            Equal(ServerConversionOutcome.Failed, result.Outcome, "Invalid path conversion fails");
            Contains("请先选择有效的游戏路径", result.Message, "Invalid path conversion explains cause");
            Equal(0, hostFactory.Created.Count, "Invalid path conversion does not create Helper client");
        }

        Equal("cn-official-official", ServerCatalog.NormalizeBranch("cn-official-default"), "ServerCatalog normalizes legacy official branch");
        Equal("cn-bilibili-default", ServerCatalog.NormalizeBranch(" cn-bilibili-default "), "ServerCatalog trims known branch");
        Equal("global-official-default", ServerCatalog.FindByBranch("global-official-default")?.Id, "ServerCatalog finds Global branch");
        Equal("GenshinImpact.exe", ServerCatalog.ExecutableName(ServerKind.Global), "ServerCatalog Global executable");
        Equal("YuanShen.exe", ServerCatalog.ExecutableName(ServerKind.BilibiliChina), "ServerCatalog Bilibili executable");
    }

    private static async Task TestVersionCheck(string root)
    {
        var installation = new GameInstallationModule();
        string cnDir = CreateCnClient(root, "version-cn", "1", "1", "mihoyo", "7.2.0");
        string exe = Path.Combine(cnDir, "YuanShen.exe");
        var provider = new FakeVersionProvider
        {
            Result = new GameVersionReport("7.2.0", "cn", "7.2.0", "7.2.0", true, false, true, true, true),
        };
        var module = new GameMaintenanceModule(installation, provider);
        var report = await module.CheckVersionAsync(exe);
        Equal("7.2.0", report.InstalledVersion, "Version report returns installed version");
        Equal(1, provider.Calls, "Version check calls provider once");
        Equal(cnDir, provider.LastDirectory, "Version check passes game directory to provider");

        var invalid = await CatchAsync(() => module.CheckVersionAsync(Path.Combine(root, "missing.exe")));
        Check(invalid is InvalidOperationException, "Version check rejects invalid game path");
        Equal(1, provider.Calls, "Invalid game path does not call provider");

        string noVersionDir = Path.Combine(root, "version-missing");
        Directory.CreateDirectory(noVersionDir);
        string noVersionExe = Path.Combine(noVersionDir, "YuanShen.exe");
        File.WriteAllText(noVersionExe, "");
        var missing = await CatchAsync(() => module.CheckVersionAsync(noVersionExe));
        Check(missing is InvalidDataException, "Version check reports missing local version before calling provider");
        Equal(1, provider.Calls, "Missing local version does not call provider");

        provider.Throw = new HttpRequestException("模拟网络失败");
        var network = await CatchAsync(() => module.CheckVersionAsync(exe));
        Check(network is HttpRequestException, "Version check surfaces provider failures");

        var localOk = module.ValidateLocal(exe);
        Check(localOk.Success, "Local validation accepts a healthy Official CN client");
        Equal("7.2.0", localOk.Version, "Local validation reports effective version");
        Contains("客户端基础校验通过", localOk.Message, "Local validation reports success detail");

        var localMissing = module.ValidateLocal(Path.Combine(root, "missing.exe"));
        Check(!localMissing.Success, "Local validation rejects an invalid path");

        var localConflict = module.ValidateLocal(Path.Combine(root, "install-version-conflict", "YuanShen.exe"));
        Check(!localConflict.Success, "Local validation rejects config/ScriptVersion mismatch");
        Contains("版本不一致", localConflict.Message, "Local validation explains version mismatch");

        string badChannelDir = Path.Combine(root, "install-bad-channel");
        Directory.CreateDirectory(Path.Combine(badChannelDir, "YuanShen_Data"));
        File.WriteAllText(Path.Combine(badChannelDir, "YuanShen.exe"), "");
        File.WriteAllText(Path.Combine(badChannelDir, "config.ini"), "[General]\r\nchannel=1\r\nsub_channel=0\r\ncps=mihoyo\r\ngame_version=7.2.0\r\n");
        var localBadChannel = module.ValidateLocal(Path.Combine(badChannelDir, "YuanShen.exe"));
        Check(!localBadChannel.Success, "Local validation rejects a channel/executable mismatch");
        Contains("客户端渠道为", localBadChannel.Message, "Local validation explains channel mismatch");
    }

    private static void TestBackupAndLog(string root)
    {
        string baseDir = Path.Combine(root, "backup-base");
        Directory.CreateDirectory(Path.Combine(baseDir, "backups"));
        File.WriteAllText(Path.Combine(baseDir, "backups", "config-001.bak"), "backup-one");
        File.WriteAllText(Path.Combine(baseDir, "backups", "ignored.txt"), "not-a-backup");
        string conversionBackup = Path.Combine(baseDir, "game-profiles", "client-diff", "genshin", "cn-to-os", "backups", "snapshot-1");
        Directory.CreateDirectory(conversionBackup);
        File.WriteAllText(Path.Combine(conversionBackup, "old.bin"), new string('x', 123));

        var backup = new BackupModule();
        var inventory = backup.Inspect(baseDir);
        Equal(2, inventory.Entries.Count, "Backup inventory finds config backup and conversion backup");
        Check(inventory.Entries.Any(e => e.Kind == "config" && e.SizeBytes == "backup-one".Length), "Backup inventory reports config backup size");
        Check(inventory.Entries.Any(e => e.Kind == "client-conversion" && e.SizeBytes == 123), "Backup inventory reports conversion backup size");
        Equal(Path.Combine(baseDir, "backups"), inventory.ConfigBackupDirectory, "Backup inventory reports config backup directory");
        Equal(Path.Combine(baseDir, "game-profiles", "client-diff", "genshin"), inventory.ConversionBackupRoot, "Backup inventory reports conversion backup root");

        var emptyInventory = backup.Inspect(Path.Combine(root, "no-backups"));
        Equal(0, emptyInventory.Entries.Count, "Backup inventory tolerates missing directories");

        var log = new AppLogBuffer();
        int changed = 0;
        log.Changed += () => changed++;
        log.Append("第一行");
        log.Append("second line");
        Check(log.Length > 0 && changed == 2, "Log buffer appends and raises Changed per line");
        string snapshot = log.Snapshot;
        Check(snapshot.Contains("第一行") && snapshot.Contains("second line"), "Log snapshot contains appended lines");
        Check(RegexTimestamp(snapshot), "Log lines carry HH:mm:ss timestamp");
        log.Append(new string('z', 10000));
        Check(log.Length <= AppLogBuffer.DefaultMaxCharacters, "Log buffer trims to max characters");
        Check(log.Snapshot.TrimEnd().EndsWith("zzzzzzzz", StringComparison.Ordinal), "Log buffer keeps the newest content when trimming");
        log.Clear();
        Equal(0, log.Length, "Log buffer clears");
        log.Append("");
        Equal(0, log.Length, "Log buffer ignores empty text");
    }

    private static bool RegexTimestamp(string snapshot) =>
        System.Text.RegularExpressions.Regex.IsMatch(snapshot, @"^\[\d{2}:\d{2}:\d{2}\] ", System.Text.RegularExpressions.RegexOptions.Multiline);

    private static async Task TestAppUpdate()
    {
        Check(AppUpdateModule.IsNewerVersion("0.2.4", "0.2.3"), "App update detects a newer patch version");
        Check(AppUpdateModule.IsNewerVersion("v0.10.0", "v0.9.9"), "App update compares numeric semver parts instead of strings");
        Check(AppUpdateModule.IsNewerVersion("0.3", "0.2.3"), "App update treats shortened versions as zero-padded");
        Check(!AppUpdateModule.IsNewerVersion("0.2.3", "0.2.3"), "App update treats identical versions as up to date");
        Check(!AppUpdateModule.IsNewerVersion("0.2.2", "0.2.3"), "App update does not flag an older Git tag as newer");
        Check(AppUpdateModule.ParseVersion("nightly") is null, "App update rejects non-version tags");

        var provider = new FakeAppUpdateProvider
        {
            Result = new AppUpdateRelease("v9.9.9", "https://github.com/CrySand/Fluent.RRA.Air/releases/tag/v9.9.9"),
        };
        var module = new AppUpdateModule(provider);
        AppUpdateCheckResult newer = await module.CheckAsync();
        Check(newer.Success, "App update module returns success for valid provider result");
        Equal("0.2.3", newer.CurrentVersion, "App update module reports running launcher version");
        Equal("9.9.9", newer.LatestVersion, "App update module normalizes v-prefixed latest tag");
        Check(newer.UpdateAvailable, "App update module flags update when latest is newer");
        Equal("https://github.com/CrySand/Fluent.RRA.Air/releases/tag/v9.9.9", newer.ReleaseUrl, "App update module keeps release page URL");
        Equal(AppUpdateModule.RepositoryUrl, newer.RepositoryUrl, "App update module exposes Git repository URL");

        provider.Result = new AppUpdateRelease("v0.2.3", "https://github.com/CrySand/Fluent.RRA.Air/releases/tag/v0.2.3");
        AppUpdateCheckResult current = await module.CheckAsync();
        Check(current.Success && !current.UpdateAvailable, "App update module reports current version as up to date");

        provider.Throw = new HttpRequestException("network down");
        AppUpdateCheckResult failed = await module.CheckAsync();
        Check(!failed.Success && !failed.UpdateAvailable, "App update module reports provider failure without update flag");
        Contains("network down", failed.ErrorMessage, "App update module preserves provider error message");
        Equal(AppUpdateModule.ReleasesLatestUrl, failed.ReleaseUrl, "App update failure still links to Git releases page");

        var latestJsonClient = new GitHubUpdateClient(new HttpClient(new StubHttpMessageHandler(request =>
            request.RequestUri!.AbsoluteUri.Contains("/releases/latest", StringComparison.Ordinal)
                ? JsonResponse("{\"tag_name\":\"v0.2.9\",\"html_url\":\"https://github.com/CrySand/Fluent.RRA.Air/releases/tag/v0.2.9\"}")
                : new HttpResponseMessage(HttpStatusCode.NotFound))));
        AppUpdateRelease latest = await latestJsonClient.GetLatestReleaseAsync();
        Equal("v0.2.9", latest.TagName, "GitHub update client reads latest release tag");
        Equal("https://github.com/CrySand/Fluent.RRA.Air/releases/tag/v0.2.9", latest.ReleaseUrl, "GitHub update client reads latest release page");

        var tagJsonClient = new GitHubUpdateClient(new HttpClient(new StubHttpMessageHandler(request =>
            request.RequestUri!.AbsoluteUri.Contains("/tags", StringComparison.Ordinal)
                ? JsonResponse("[{\"name\":\"v0.2.2\"},{\"name\":\"v0.9.0\"},{\"name\":\"nightly\"}]")
                : new HttpResponseMessage(HttpStatusCode.NotFound))));
        AppUpdateRelease fromTags = await tagJsonClient.GetLatestReleaseAsync();
        Equal("v0.9.0", fromTags.TagName, "GitHub update client falls back to the highest version tag");
        Equal("https://github.com/CrySand/Fluent.RRA.Air/releases/tag/v0.9.0", fromTags.ReleaseUrl, "GitHub tag fallback builds release page URL");
    }

    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static async Task TestApplication(string root)
    {
        string cnDir = CreateCnClient(root, "app-cn", "14", "0", "bilibili", "7.2.0");
        string exe = Path.Combine(cnDir, "YuanShen.exe");
        string settingsPath = Path.Combine(root, "app-settings.json");
        var hostFactory = new FakeHostFactory();
        var converter = new FakeConverter();
        var profiles = new FakeProfileService();
        var provider = new FakeVersionProvider
        {
            Result = new GameVersionReport("7.2.0", "cn", "7.2.0", "7.3.0", false, true, true, false, false),
        };
        var updateProvider = new FakeAppUpdateProvider
        {
            Result = new AppUpdateRelease("v0.2.3", "https://github.com/CrySand/Fluent.RRA.Air/releases/tag/v0.2.3"),
        };

        await using (var app = new AirApplication(settingsPath, hostFactory, converter, profiles, provider, updateProvider))
        {
            app.Settings.GamePath = exe;
            app.Settings.ServerIndex = 2;
            app.Settings.ServerBranch = "cn-bilibili-default";
            app.Settings.WindowMode = 2;
            app.Settings.OverrideResolution = true;
            app.Settings.Width = 2560;
            app.Settings.Height = 1440;
            app.SaveSettings();

            var request = app.BuildLaunchRequest();
            Equal(exe, request.GamePath, "Facade launch request carries game path");
            Equal(ServerKind.BilibiliChina, request.Server, "Facade launch request carries selected server");
            Equal(WindowMode.Borderless, request.WindowMode, "Facade launch request carries window mode");
            Check(request.OverrideResolution, "Facade launch request carries override flag");
            Equal(2560, request.Width, "Facade launch request carries width");
            Equal(1440, request.Height, "Facade launch request carries height");

            var summary = app.FormatCurrentChannelSummary();
            Contains("cps=bilibili", summary, "Facade formats current channel summary");
            app.AppendCurrentChannelSummary(exe);
            Check(app.Log.Snapshot.Contains("cps=bilibili"), "Facade appends channel summary to log");

            var launch = await app.LaunchGameAsync();
            Check(launch.Success && app.Launch.IsRunning, "Facade launches through launch module");
            await app.StopGameAsync(true, "测试");
            Check(!app.Launch.IsRunning, "Facade stops launch module");

            var report = await app.CheckVersionAsync();
            Equal("7.2.0", report.InstalledVersion, "Facade version check returns provider report");
            Equal(cnDir, provider.LastDirectory, "Facade version check inspects configured game path");

            await app.DownloadServerProfileAsync();
            Equal(1, profiles.DownloadCalls, "Facade forwards server profile download to profile service");

            var updateReport = await app.CheckAppUpdateAsync();
            Check(updateReport.Success, "Facade app update check succeeds through provider");
            Equal("0.2.3", updateReport.LatestVersion, "Facade app update check returns latest Git version");
            Check(!updateReport.UpdateAvailable, "Facade reports up to date when Git version equals current");
            Equal(1, updateProvider.Calls, "Facade forwards app update check to provider");

            // ApplyServerConversion persists target settings when conversion succeeds.
            app.ApplyServerConversion(new ServerConversionResult(
                ServerConversionOutcome.Success,
                ServerKind.OfficialChina,
                "cn-official-official",
                exe,
                "转换已完成：官方服（国服）。"));
            Equal(1, app.Settings.ServerIndex, "ApplyServerConversion updates server index");
            Equal("cn-official-official", app.Settings.ServerBranch, "ApplyServerConversion updates server branch");
            app.Settings.ServerIndex = 2;
            app.Settings.ServerBranch = "cn-bilibili-default";
            app.SaveSettings();
        }

        var reloadedStore = new SettingsStore(settingsPath);
        var reloaded = reloadedStore.Load(out string? warning);
        Check(warning is null, "Facade-saved settings reload cleanly");
        Equal(exe, reloaded.GamePath, "Facade settings preserve game path across restart");
        Equal(2, reloaded.WindowMode, "Facade settings preserve window mode across restart");
        Equal(2560d, reloaded.Width, "Facade settings preserve width across restart");
        Equal(1440d, reloaded.Height, "Facade settings preserve height across restart");
        Equal("cn-bilibili-default", reloaded.ServerBranch, "Facade settings preserve server branch across restart");
    }
}

internal sealed class InlineProgress<T>(Action<T> handler) : IProgress<T>
{
    public void Report(T value) => handler(value);
}

internal sealed class FakeHostFactory : IHostClientFactory
{
    public List<FakeHost> Created { get; } = [];
    public Action<FakeHost>? Configure { get; set; }

    public IHostClient Create()
    {
        var host = new FakeHost();
        Configure?.Invoke(host);
        lock (Created) Created.Add(host);
        return host;
    }
}

internal sealed class FakeHost : IHostClient
{
    public event Action<uint, string>? HostEvent;
    public bool IsConnected { get; private set; }
    public int HelperProcessId { get; set; } = 4242;
    public List<(string Command, string PayloadJson)> Sent { get; } = [];
    public int StartResult { get; set; }
    public int ConvertResult { get; set; }
    public int InitialPid { get; set; } = 1234;
    public volatile bool ProcessAlive = true;
    public bool StartHelperCalled { get; set; }
    public bool ShutdownCalled { get; set; }
    public bool StartHelperThrows { get; set; }

    public Task StartHelperAsync()
    {
        StartHelperCalled = true;
        if (StartHelperThrows) throw new IOException("模拟 Helper 不存在");
        IsConnected = true;
        return Task.CompletedTask;
    }

    public Task<JsonElement> SendAsync(string command, object payload, int timeoutMs = 60000)
    {
        lock (Sent) Sent.Add((command, JsonSerializer.Serialize(payload)));
        object body = command switch
        {
            "start" => new { result = StartResult, data = new { } },
            "convert-server" => new { result = ConvertResult, data = new { } },
            "poll" => new
            {
                result = 0,
                data = new
                {
                    processId = (uint)InitialPid,
                    processAlive = ProcessAlive ? 1u : 0u,
                },
            },
            _ => new { result = 0, data = new { } },
        };
        return Task.FromResult(JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(body)));
    }

    public Task ShutdownAsync()
    {
        ShutdownCalled = true;
        IsConnected = false;
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public void RaiseLog(string text) => HostEvent?.Invoke(1, text);
}

internal sealed class FakeConverter : IClientConverter
{
    public int Calls { get; private set; }
    public string? LastDirection { get; private set; }
    public string? LastSource { get; private set; }
    public bool SimulateFiles { get; set; }
    public Exception? Throw { get; set; }

    public Task ConvertClientAsync(string gameExecutablePath, string direction, Action<string>? progress, CancellationToken cancellationToken = default)
    {
        Calls++;
        LastDirection = direction;
        LastSource = gameExecutablePath;
        if (Throw is not null) throw Throw;
        if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
        progress?.Invoke("Official client manifests: CN / Global");
        progress?.Invoke("chunks 1/2");
        progress?.Invoke("verified 1");
        progress?.Invoke("Dry-run complete: ok");
        if (SimulateFiles)
        {
            string dir = Path.GetDirectoryName(gameExecutablePath)!;
            if (direction == "cn-to-os")
            {
                File.WriteAllText(Path.Combine(dir, "GenshinImpact.exe"), "");
                Directory.CreateDirectory(Path.Combine(dir, "GenshinImpact_Data"));
                File.WriteAllText(Path.Combine(dir, "GenshinImpact_Data", "dummy.bin"), "x");
            }
            else
            {
                File.WriteAllText(Path.Combine(dir, "YuanShen.exe"), "");
                Directory.CreateDirectory(Path.Combine(dir, "YuanShen_Data"));
                File.WriteAllText(Path.Combine(dir, "YuanShen_Data", "dummy.bin"), "x");
            }
        }
        return Task.CompletedTask;
    }
}

internal sealed class FakeProfileService : IChannelProfileService
{
    public ChannelProfileStatus Status { get; set; } =
        new("r1", "1.0", "ready", 0, true, true, "");
    public int PrepareCalls { get; private set; }
    public int CommitCalls { get; private set; }
    public int RollbackCalls { get; private set; }
    public ChannelChange? LastRolledBack { get; private set; }
    public ServerKind? LastPrepareTarget { get; private set; }
    public string? LastGameDirectory { get; private set; }

    public int DownloadCalls { get; private set; }

    public Task<ChannelProfileStatus> GetStatusAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Status);

    public Task DownloadBilibiliSdkAsync()
    {
        DownloadCalls++;
        return Task.CompletedTask;
    }

    public Task<ChannelChange> PrepareAsync(ServerKind target, string gameDirectory, CancellationToken cancellationToken = default)
    {
        PrepareCalls++;
        LastPrepareTarget = target;
        LastGameDirectory = gameDirectory;
        return Task.FromResult(new ChannelChange());
    }

    public void Rollback(ChannelChange? change)
    {
        RollbackCalls++;
        LastRolledBack = change;
    }

    public void Commit(ChannelChange? change) => CommitCalls++;
}

internal sealed class FakeVersionProvider : IVersionCheckProvider
{
    public int Calls { get; private set; }
    public string? LastDirectory { get; private set; }
    public GameVersionReport? Result { get; set; }
    public Exception? Throw { get; set; }

    public Task<GameVersionReport> CheckVersionAsync(string gameDirectory, CancellationToken cancellationToken = default)
    {
        Calls++;
        LastDirectory = gameDirectory;
        if (Throw is not null) throw Throw;
        return Task.FromResult(Result ?? throw new InvalidOperationException("FakeVersionProvider.Result is not configured"));
    }
}

internal sealed class FakeAppUpdateProvider : IAppUpdateProvider
{
    public int Calls { get; private set; }
    public AppUpdateRelease? Result { get; set; }
    public Exception? Throw { get; set; }

    public Task<AppUpdateRelease> GetLatestReleaseAsync(CancellationToken cancellationToken = default)
    {
        Calls++;
        if (Throw is not null) throw Throw;
        return Task.FromResult(Result ?? throw new InvalidOperationException("FakeAppUpdateProvider.Result is not configured"));
    }
}

internal sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(responder(request));
}
