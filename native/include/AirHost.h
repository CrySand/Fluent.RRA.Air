// SPDX-License-Identifier: MIT
#pragma once

#include <stdint.h>

#if defined(_WIN32)
#define AIR_HOST_API __declspec(dllexport)
#define AIR_HOST_CALL __stdcall
#else
#define AIR_HOST_API
#define AIR_HOST_CALL
#endif

#ifdef __cplusplus
extern "C" {
#endif

enum
{
    AIR_HOST_ABI_VERSION = 1,
};

enum AirHostResult : int32_t
{
    AirHostOk = 0,
    AirHostInvalidArgument = 1,
    AirHostBusy = 2,
    AirHostFileMissing = 3,
    AirHostServerMismatch = 4,
    AirHostConfigFailed = 5,
    AirHostProcessCreateFailed = 6,
    AirHostInternalError = 7,
};

// Event kinds: 1 = log line, 2 = status line.
typedef void (AIR_HOST_CALL* AirHostEventCallback)(uint32_t kind, const wchar_t* text, void* userData);

typedef struct AirHostConfig
{
    uint32_t Size;
    const wchar_t* BackupDirectory;
    AirHostEventCallback Event;
    void* UserData;
} AirHostConfig;

typedef struct AirHostStartRequest
{
    uint32_t Size;
    const wchar_t* GamePath;
    int32_t ServerKind;         // 0 auto, 1 official CN, 2 Bilibili, 3 Global
    int32_t WindowMode;         // 0 keep, 1 windowed, 2 borderless, 3 fullscreen, 4 exclusive fullscreen
    int32_t Width;              // Used when OverrideResolution != 0
    int32_t Height;
    uint32_t OverrideResolution;
} AirHostStartRequest;

typedef struct AirHostState
{
    uint32_t Size;
    uint32_t Running;
    uint32_t ProcessAlive;
    uint32_t ProcessId;
    uint64_t ExitCode;
    uint32_t LastError;
} AirHostState;

AIR_HOST_API uint32_t AIR_HOST_CALL AirHost_GetAbiVersion(void);
AIR_HOST_API int32_t AIR_HOST_CALL AirHost_Create(const AirHostConfig* config, void** handle);
AIR_HOST_API void AIR_HOST_CALL AirHost_Destroy(void* handle);
AIR_HOST_API int32_t AIR_HOST_CALL AirHost_Start(void* handle, const AirHostStartRequest* request);
AIR_HOST_API int32_t AIR_HOST_CALL AirHost_Poll(void* handle, AirHostState* state);
AIR_HOST_API void AIR_HOST_CALL AirHost_Stop(void* handle, int32_t terminateProcess, const wchar_t* reason);
AIR_HOST_API int32_t AIR_HOST_CALL AirHost_ConvertServer(void* handle, const wchar_t* gameExecutablePath, int32_t serverKind);

#ifdef __cplusplus
}
#endif
