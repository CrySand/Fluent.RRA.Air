// SPDX-License-Identifier: MIT

#pragma once

#include <string>
#include <string_view>

namespace snap_rra
{
    enum class ServerKind : int
    {
        Auto = 0,
        OfficialChina = 1,
        BilibiliChina = 2,
        Global = 3,
    };

    struct ServerProfile
    {
        ServerKind kind;
        const wchar_t* executableName;
        int channel;
        int subChannel;
        const char* cps;
    };

    const ServerProfile& GetServerProfile(ServerKind kind) noexcept;

    struct ChannelValues
    {
        int channel = -1;
        int subChannel = -1;
        std::string cps;
    };

    ChannelValues ReadChannelConfig(std::string_view contents) noexcept;

    // Updates only the existing channel= / sub_channel= values in [General].
    // All other keys, comments and original line endings are preserved byte-for-byte.
    std::string UpdateChannelConfig(std::string_view contents, int channel, int subChannel, std::string_view cps = {});
}
