// SPDX-License-Identifier: MIT
#include "AirHost.h"
#include "ServerConfig.h"

#include <Windows.h>

#include <cstdio>
#include <cstring>
#include <cwchar>
#include <filesystem>
#include <fstream>
#include <iterator>
#include <string>
#include <string_view>
#include <system_error>

namespace
{
    using snap_rra::ChannelValues;
    using snap_rra::GetServerProfile;
    using snap_rra::ReadChannelConfig;
    using snap_rra::ServerKind;
    using snap_rra::ServerProfile;
    using snap_rra::UpdateChannelConfig;

    const wchar_t* ServerLabel(ServerKind kind) noexcept
    {
        switch (kind)
        {
        case ServerKind::OfficialChina: return L"官方服（国服）";
        case ServerKind::BilibiliChina: return L"渠道服（Bilibili）";
        case ServerKind::Global: return L"国际服（Global）";
        default: return L"自动";
        }
    }

    class AirHostEngine
    {
    public:
        explicit AirHostEngine(const AirHostConfig& config)
            : backupDirectory(config.BackupDirectory ? config.BackupDirectory : L""),
              event(config.Event),
              userData(config.UserData)
        {
        }

        ~AirHostEngine()
        {
            StopInternal(true, L"销毁 Host 会话");
        }

        int32_t Start(const AirHostStartRequest& request)
        {
            if (request.Size != sizeof(request) || request.GamePath == nullptr || *request.GamePath == L'\0')
            {
                return AirHostInvalidArgument;
            }
            if (process != nullptr)
            {
                return AirHostBusy;
            }
            if (request.ServerKind < 0 || request.ServerKind > 3)
            {
                return AirHostInvalidArgument;
            }
            if (request.WindowMode < 0 || request.WindowMode > 4)
            {
                return AirHostInvalidArgument;
            }
            if (request.OverrideResolution != 0 &&
                (request.Width < 320 || request.Width > 7680 || request.Height < 180 || request.Height > 4320))
            {
                return AirHostInvalidArgument;
            }

            gamePath = request.GamePath;
            const ServerKind selectedServer = static_cast<ServerKind>(request.ServerKind);
            const ServerProfile& profile = GetServerProfile(selectedServer);
            std::error_code existsError;
            const std::filesystem::path executable(gamePath);
            if (!std::filesystem::is_regular_file(executable, existsError))
            {
                Emit(1, L"游戏可执行文件不存在。");
                return AirHostFileMissing;
            }
            if (profile.executableName != nullptr && _wcsicmp(executable.filename().c_str(), profile.executableName) != 0)
            {
                Emit(1, L"所选服务器与客户端可执行文件不匹配。");
                return AirHostServerMismatch;
            }
            if (!ApplyServer(selectedServer))
            {
                return AirHostConfigFailed;
            }

            const std::wstring workingDirectory = executable.parent_path().wstring();
            std::wstring commandLine = L"\"" + gamePath + L"\"";
            const auto appendArgument = [&commandLine](std::wstring_view argument)
            {
                commandLine.push_back(L' ');
                commandLine.append(argument);
            };
            switch (request.WindowMode)
            {
            case 1: appendArgument(L"-screen-fullscreen 0"); break;
            case 2: appendArgument(L"-popupwindow"); appendArgument(L"-screen-fullscreen 0"); break;
            case 3: appendArgument(L"-screen-fullscreen 1"); break;
            case 4: appendArgument(L"-window-mode exclusive"); appendArgument(L"-screen-fullscreen 1"); break;
            default: break;
            }
            if (request.OverrideResolution != 0)
            {
                appendArgument(L"-screen-width " + std::to_wstring(request.Width));
                appendArgument(L"-screen-height " + std::to_wstring(request.Height));
            }
            STARTUPINFOW startup{};
            startup.cb = sizeof(startup);
            PROCESS_INFORMATION created{};
            Emit(1, L"正在启动游戏…");
            if (CreateProcessW(gamePath.c_str(), commandLine.data(), nullptr, nullptr, FALSE,
                    CREATE_UNICODE_ENVIRONMENT | CREATE_NEW_PROCESS_GROUP,
                    nullptr, workingDirectory.c_str(), &startup, &created) == FALSE)
            {
                lastError = GetLastError();
                Emit(1, (L"CreateProcessW 失败，Win32=" + std::to_wstring(lastError) + L"。").c_str());
                return AirHostProcessCreateFailed;
            }
            if (created.hThread != nullptr)
            {
                CloseHandle(created.hThread);
            }
            process = created.hProcess;
            processId = created.dwProcessId;
            running = true;
            Emit(1, (L"游戏已启动，PID " + std::to_wstring(processId) + L"。").c_str());
            Emit(2, L"游戏运行中");
            return AirHostOk;
        }

        int32_t Poll(AirHostState* state)
        {
            if (state == nullptr || state->Size != sizeof(*state))
            {
                return AirHostInvalidArgument;
            }
            state->Running = 0;
            state->ProcessAlive = 0;
            state->ProcessId = 0;
            state->ExitCode = 0;
            state->LastError = lastError;
            if (process == nullptr)
            {
                return AirHostOk;
            }
            DWORD exitCode = 0;
            const bool gotExitCode = GetExitCodeProcess(process, &exitCode) != FALSE;
            const bool alive = gotExitCode && exitCode == STILL_ACTIVE && WaitForSingleObject(process, 0) == WAIT_TIMEOUT;
            state->ProcessId = processId;
            state->ProcessAlive = alive ? 1u : 0u;
            state->Running = alive ? 1u : 0u;
            if (!alive)
            {
                state->ExitCode = gotExitCode ? exitCode : 0;
                running = false;
            }
            return AirHostOk;
        }

        void Stop(int32_t terminateProcess, const wchar_t* reason)
        {
            StopInternal(terminateProcess != 0, reason ? reason : L"");
        }

        int32_t ConvertServer(const wchar_t* gameExecutablePath, int32_t requestedKind)
        {
            if (gameExecutablePath == nullptr || *gameExecutablePath == L'\0' ||
                requestedKind < static_cast<int32_t>(ServerKind::OfficialChina) ||
                requestedKind > static_cast<int32_t>(ServerKind::Global))
            {
                return AirHostInvalidArgument;
            }
            if (process != nullptr)
            {
                Emit(1, L"游戏会话正在运行，不能转换服务器；请先结束游戏。");
                return AirHostBusy;
            }
            const ServerKind kind = static_cast<ServerKind>(requestedKind);
            const ServerProfile& profile = GetServerProfile(kind);
            const std::filesystem::path executable(gameExecutablePath);
            std::error_code error;
            if (!std::filesystem::is_regular_file(executable, error))
            {
                Emit(1, L"服务器转换失败：目标客户端可执行文件不存在。");
                return AirHostFileMissing;
            }
            if (profile.executableName == nullptr || _wcsicmp(executable.filename().c_str(), profile.executableName) != 0)
            {
                Emit(1, L"服务器转换失败：所选渠道与客户端可执行文件不匹配。");
                return AirHostServerMismatch;
            }
            const std::wstring previousGamePath = gamePath;
            gamePath = executable.wstring();
            const bool converted = ApplyServer(kind);
            gamePath = previousGamePath;
            return converted ? AirHostOk : AirHostConfigFailed;
        }

    private:
        void Emit(uint32_t kind, const wchar_t* text) noexcept
        {
            if (event != nullptr)
            {
                event(kind, text, userData);
            }
        }

        bool ReadFile(const std::filesystem::path& path, std::string& contents) const
        {
            std::ifstream input(path, std::ios::binary);
            if (!input)
            {
                return false;
            }
            contents.assign(std::istreambuf_iterator<char>(input), std::istreambuf_iterator<char>());
            return true;
        }

        bool WriteFile(const std::filesystem::path& path, const std::string& contents) const
        {
            std::ofstream output(path, std::ios::binary | std::ios::trunc);
            if (!output)
            {
                return false;
            }
            output.write(contents.data(), static_cast<std::streamsize>(contents.size()));
            output.flush();
            return output.good();
        }

        bool ApplyServer(ServerKind kind)
        {
            if (kind == ServerKind::Auto)
            {
                Emit(1, L"服务器：自动（保持现有 config.ini 渠道设置不变）");
                return true;
            }
            const ServerProfile& profile = GetServerProfile(kind);
            const std::filesystem::path directory = std::filesystem::path(gamePath).parent_path();
            const std::filesystem::path configPath = directory / L"config.ini";
            std::string original;
            if (!ReadFile(configPath, original))
            {
                Emit(1, (L"无法读取游戏渠道配置：" + configPath.wstring()).c_str());
                return false;
            }
            const ChannelValues before = ReadChannelConfig(original);
            const std::string updated = UpdateChannelConfig(original, profile.channel, profile.subChannel, profile.cps);
            const ChannelValues after = ReadChannelConfig(updated);
            if (after.channel != profile.channel || after.subChannel != profile.subChannel || after.cps != profile.cps)
            {
                Emit(1, L"config.ini 缺少 [General] channel/sub_channel/cps，未修改。");
                return false;
            }
            std::wstring info = L"服务器：" + std::wstring(ServerLabel(kind));
            if (updated != original)
            {
                std::error_code error;
                const std::filesystem::path backupRoot = backupDirectory.empty() ? directory / L"air-config-backups" : std::filesystem::path(backupDirectory);
                std::filesystem::create_directories(backupRoot, error);
                SYSTEMTIME now{};
                GetLocalTime(&now);
                wchar_t stamp[96]{};
                std::swprintf(stamp, std::size(stamp), L"%04u%02u%02u_%02u%02u%02u_%03u", now.wYear, now.wMonth, now.wDay,
                    now.wHour, now.wMinute, now.wSecond, now.wMilliseconds);
                const std::wstring backupStem = std::wstring(L"config_") + stamp + L"_" + profile.executableName;
                std::filesystem::path backupPath = backupRoot / (backupStem + L".bak");
                for (unsigned suffix = 1; suffix < 1000; ++suffix)
                {
                    std::error_code existsError;
                    if (!std::filesystem::exists(backupPath, existsError) || existsError)
                    {
                        break;
                    }
                    backupPath = backupRoot / (backupStem + L"_" + std::to_wstring(suffix) + L".bak");
                }
                if (!WriteFile(backupPath, original) || !WriteFile(configPath, updated))
                {
                    Emit(1, L"写入 config.ini 或其备份失败，已取消修改。");
                    return false;
                }
                info += L"；config.ini 已写入 channel=" + std::to_wstring(profile.channel) +
                    L", sub_channel=" + std::to_wstring(profile.subChannel) +
                    L", cps=" + std::wstring(profile.cps, profile.cps + std::strlen(profile.cps)) +
                    L"；备份：" + backupPath.wstring();
            }
            else
            {
                info += L"；config.ini 已是 channel=" + std::to_wstring(profile.channel) +
                    L", sub_channel=" + std::to_wstring(profile.subChannel) +
                    L", cps=" + std::wstring(profile.cps, profile.cps + std::strlen(profile.cps)) +
                    L"，无需修改。";
            }
            Emit(1, info.c_str());
            return true;
        }

        void StopInternal(bool terminate, const wchar_t* reason)
        {
            if (process == nullptr)
            {
                return;
            }
            const bool alive = WaitForSingleObject(process, 0) == WAIT_TIMEOUT;
            if (terminate && alive)
            {
                TerminateProcess(process, 1);
                WaitForSingleObject(process, 5000);
                Emit(1, L"已结束游戏进程。");
            }
            CloseHandle(process);
            process = nullptr;
            running = false;
            if (reason != nullptr && *reason != L'\0')
            {
                Emit(1, (L"会话停止：" + std::wstring(reason)).c_str());
            }
            Emit(2, L"已停止");
        }

        std::wstring backupDirectory;
        AirHostEventCallback event = nullptr;
        void* userData = nullptr;
        std::wstring gamePath;
        HANDLE process = nullptr;
        DWORD processId = 0;
        bool running = false;
        DWORD lastError = 0;
    };
}

extern "C"
{
    AIR_HOST_API uint32_t AIR_HOST_CALL AirHost_GetAbiVersion(void)
    {
        return AIR_HOST_ABI_VERSION;
    }

    AIR_HOST_API int32_t AIR_HOST_CALL AirHost_Create(const AirHostConfig* config, void** handle)
    {
        if (config == nullptr || handle == nullptr || config->Size != sizeof(AirHostConfig))
        {
            return AirHostInvalidArgument;
        }
        *handle = nullptr;
        try
        {
            *handle = new AirHostEngine(*config);
            return AirHostOk;
        }
        catch (...)
        {
            return AirHostInternalError;
        }
    }

    AIR_HOST_API void AIR_HOST_CALL AirHost_Destroy(void* handle)
    {
        if (handle == nullptr)
        {
            return;
        }
        try
        {
            delete static_cast<AirHostEngine*>(handle);
        }
        catch (...)
        {
        }
    }

    AIR_HOST_API int32_t AIR_HOST_CALL AirHost_Start(void* handle, const AirHostStartRequest* request)
    {
        if (handle == nullptr || request == nullptr)
        {
            return AirHostInvalidArgument;
        }
        try
        {
            return static_cast<AirHostEngine*>(handle)->Start(*request);
        }
        catch (...)
        {
            return AirHostInternalError;
        }
    }

    AIR_HOST_API int32_t AIR_HOST_CALL AirHost_Poll(void* handle, AirHostState* state)
    {
        if (handle == nullptr)
        {
            return AirHostInvalidArgument;
        }
        try
        {
            return static_cast<AirHostEngine*>(handle)->Poll(state);
        }
        catch (...)
        {
            return AirHostInternalError;
        }
    }

    AIR_HOST_API void AIR_HOST_CALL AirHost_Stop(void* handle, int32_t terminateProcess, const wchar_t* reason)
    {
        if (handle == nullptr)
        {
            return;
        }
        try
        {
            static_cast<AirHostEngine*>(handle)->Stop(terminateProcess, reason);
        }
        catch (...)
        {
        }
    }

    AIR_HOST_API int32_t AIR_HOST_CALL AirHost_ConvertServer(void* handle, const wchar_t* gameExecutablePath, int32_t serverKind)
    {
        if (handle == nullptr)
        {
            return AirHostInvalidArgument;
        }
        try
        {
            return static_cast<AirHostEngine*>(handle)->ConvertServer(gameExecutablePath, serverKind);
        }
        catch (...)
        {
            return AirHostInternalError;
        }
    }
}
