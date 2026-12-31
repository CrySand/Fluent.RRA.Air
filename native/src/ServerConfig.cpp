// SPDX-License-Identifier: MIT

#include "ServerConfig.h"

#include <cctype>
#include <charconv>

namespace snap_rra
{
    namespace
    {
        constexpr ServerProfile kProfiles[] = {
            { ServerKind::Auto, nullptr, -1, -1, "" },
            { ServerKind::OfficialChina, L"YuanShen.exe", 1, 1, "mihoyo" },
            { ServerKind::BilibiliChina, L"YuanShen.exe", 14, 0, "bilibili" },
            { ServerKind::Global, L"GenshinImpact.exe", 1, 0, "mihoyo" },
        };

        std::string_view TrimView(std::string_view value) noexcept
        {
            while (!value.empty() && (value.front() == ' ' || value.front() == '\t' || value.front() == '\r'))
            {
                value.remove_prefix(1);
            }
            while (!value.empty() && (value.back() == ' ' || value.back() == '\t' || value.back() == '\r'))
            {
                value.remove_suffix(1);
            }
            return value;
        }

        std::string AsciiLower(std::string_view value)
        {
            std::string lower(value);
            for (char& c : lower)
            {
                if (c >= 'A' && c <= 'Z')
                {
                    c = static_cast<char>(c - 'A' + 'a');
                }
            }
            return lower;
        }

        int ParseDecimal(std::string_view value) noexcept
        {
            const std::string_view trimmed = TrimView(value);
            if (trimmed.empty())
            {
                return -1;
            }
            int parsed = -1;
            const auto [end, ec] = std::from_chars(trimmed.data(), trimmed.data() + trimmed.size(), parsed);
            return ec == std::errc{} && end == trimmed.data() + trimmed.size() ? parsed : -1;
        }
    }

    const ServerProfile& GetServerProfile(ServerKind kind) noexcept
    {
        for (const ServerProfile& profile : kProfiles)
        {
            if (profile.kind == kind)
            {
                return profile;
            }
        }
        return kProfiles[0];
    }

    ChannelValues ReadChannelConfig(std::string_view contents) noexcept
    {
        ChannelValues result{};
        bool general = false;
        while (!contents.empty())
        {
            const std::size_t newline = contents.find('\n');
            std::string_view line = newline == std::string_view::npos ? contents : contents.substr(0, newline);
            contents = newline == std::string_view::npos ? std::string_view{} : contents.substr(newline + 1);
            if (!line.empty() && line.back() == '\r')
            {
                line.remove_suffix(1);
            }
            if (line.size() >= 3 && static_cast<unsigned char>(line[0]) == 0xEF &&
                static_cast<unsigned char>(line[1]) == 0xBB && static_cast<unsigned char>(line[2]) == 0xBF)
            {
                line.remove_prefix(3);
            }
            const std::string_view trimmed = TrimView(line);
            if (trimmed.size() >= 2 && trimmed.front() == '[' && trimmed.back() == ']')
            {
                general = AsciiLower(TrimView(trimmed.substr(1, trimmed.size() - 2))) == "general";
                continue;
            }
            if (!general || trimmed.empty() || trimmed.front() == ';' || trimmed.front() == '#')
            {
                continue;
            }
            const std::size_t equals = trimmed.find('=');
            if (equals == std::string_view::npos)
            {
                continue;
            }
            const std::string key = AsciiLower(TrimView(trimmed.substr(0, equals)));
            if (key == "channel")
            {
                result.channel = ParseDecimal(trimmed.substr(equals + 1));
            }
            else if (key == "sub_channel")
            {
                result.subChannel = ParseDecimal(trimmed.substr(equals + 1));
            }
            else if (key == "cps")
            {
                result.cps = std::string(TrimView(trimmed.substr(equals + 1)));
            }
        }
        return result;
    }

    std::string UpdateChannelConfig(std::string_view contents, int channel, int subChannel, std::string_view cps)
    {
        std::string output;
        output.reserve(contents.size() + 16);
        bool general = false;
        bool first = true;
        while (!contents.empty())
        {
            const std::size_t newline = contents.find('\n');
            const bool hasNewline = newline != std::string_view::npos;
            std::string_view line = hasNewline ? contents.substr(0, newline) : contents;
            contents = hasNewline ? contents.substr(newline + 1) : std::string_view{};
            const bool hadCarriageReturn = !line.empty() && line.back() == '\r';
            std::string_view contentLine = hadCarriageReturn ? line.substr(0, line.size() - 1) : line;
            std::string_view sectionLine = contentLine;
            if (first && contentLine.size() >= 3 && static_cast<unsigned char>(contentLine[0]) == 0xEF &&
                static_cast<unsigned char>(contentLine[1]) == 0xBB && static_cast<unsigned char>(contentLine[2]) == 0xBF)
            {
                sectionLine.remove_prefix(3);
            }
            first = false;
            const std::string_view trimmed = TrimView(sectionLine);
            if (trimmed.size() >= 2 && trimmed.front() == '[' && trimmed.back() == ']')
            {
                general = AsciiLower(TrimView(trimmed.substr(1, trimmed.size() - 2))) == "general";
                output.append(contentLine);
            }
            else
            {
                bool replaced = false;
                if (general && !trimmed.empty() && trimmed.front() != ';' && trimmed.front() != '#')
                {
                    const std::size_t equals = trimmed.find('=');
                    if (equals != std::string_view::npos)
                    {
                        const std::string key = AsciiLower(TrimView(trimmed.substr(0, equals)));
                        const std::size_t leading = static_cast<std::size_t>(trimmed.data() - line.data());
                        if (key == "channel" || key == "sub_channel")
                        {
                            output.append(line.substr(0, leading));
                            output += key;
                            output.push_back('=');
                            output += std::to_string(key == "channel" ? channel : subChannel);
                            replaced = true;
                        }
                        else if (key == "cps" && !cps.empty())
                        {
                            output.append(line.substr(0, leading));
                            output += "cps=";
                            output += cps;
                            replaced = true;
                        }
                    }
                }
                if (!replaced)
                {
                    output.append(contentLine);
                }
            }
            if (hadCarriageReturn)
            {
                output.push_back('\r');
            }
            if (hasNewline)
            {
                output.push_back('\n');
            }
        }
        return output;
    }
}
