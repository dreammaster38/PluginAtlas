// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

#include "public.sdk/source/vst/hosting/module.h"
#include "pluginterfaces/vst/ivstaudioprocessor.h"
#include <windows.h>
#include <filesystem>
#include <fstream>
#include <sstream>
#include <stdexcept>
#include <string>

namespace {
std::string utf8(const std::wstring& value) {
    if (value.empty()) return {};
    const int size = WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS, value.data(),
        static_cast<int>(value.size()), nullptr, 0, nullptr, nullptr);
    if (size == 0) throw std::runtime_error("Invalid Unicode path.");
    std::string result(size, '\0');
    WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS, value.data(),
        static_cast<int>(value.size()), result.data(), size, nullptr, nullptr);
    return result;
}

std::string jsonString(const std::string& value) {
    std::string result = "\"";
    constexpr char hex[] = "0123456789abcdef";
    for (unsigned char ch : value) {
        switch (ch) {
        case '"': result += "\\\""; break;
        case '\\': result += "\\\\"; break;
        default:
            if (ch < 0x20) {
                result += "\\u00";
                result += hex[ch >> 4]; result += hex[ch & 15];
            } else result += static_cast<char>(ch);
        }
    }
    return result + '"';
}

void writeResult(const std::filesystem::path& output, const std::string& json) {
    std::ofstream file(output, std::ios::binary | std::ios::trunc);
    file.exceptions(std::ios::badbit | std::ios::failbit);
    file << json;
    file.close();
}
}

int wmain(int argc, wchar_t** argv) {
    SetErrorMode(SEM_FAILCRITICALERRORS | SEM_NOGPFAULTERRORBOX);
    // One module per process. A result file prevents plugin stdout from corrupting JSON.
    if (argc != 5 || std::wstring(argv[1]) != L"--plugin" || std::wstring(argv[3]) != L"--output")
        return 2;
    const std::filesystem::path output(argv[4]);
    try {
        const auto path = std::filesystem::absolute(std::filesystem::path(argv[2]));
        std::string error;
        // Resolve the x64 bundle binary with wide paths before entering the SDK.
        // This also avoids legacy ANSI-path handling in the SDK's bundle resolver.
        const auto binary = std::filesystem::is_directory(path)
            ? path / L"Contents" / L"x86_64-win" / path.filename() : path;
        auto module = VST3::Hosting::Module::create(utf8(binary.wstring()), error);
        if (!module) throw std::runtime_error(error.empty() ? "Module could not be loaded." : error);
        const auto& factory = module->getFactory();
        const auto vendor = factory.info().vendor();
        std::ostringstream json;
        json << "{\"protocolVersion\":1,\"modulePath\":" << jsonString(utf8(path.wstring()))
             << ",\"vendor\":" << jsonString(vendor) << ",\"classes\":[";
        bool first = true;
        for (const auto& info : factory.classInfos()) {
            if (info.category() != kVstAudioEffectClass) continue;
            if (!first) json << ',';
            first = false;
            json << "{\"classId\":" << jsonString(info.ID().toString())
                 << ",\"name\":" << jsonString(info.name())
                 << ",\"vendor\":" << jsonString(info.vendor().empty() ? vendor : info.vendor())
                 << ",\"version\":" << jsonString(info.version())
                 << ",\"category\":" << jsonString(info.category())
                 << ",\"subCategories\":[";
            bool firstCategory = true;
            for (const auto& category : info.subCategories()) {
                if (!firstCategory) json << ',';
                firstCategory = false;
                json << jsonString(category);
            }
            json << "]}";
        }
        json << "]}";
        // Include unloading in the parent's timeout; do not report success before ExitDll.
        module.reset();
        writeResult(output, json.str());
        return 0;
    } catch (const std::exception& ex) {
        try { writeResult(output, "{\"protocolVersion\":1,\"error\":" + jsonString(ex.what()) + "}"); }
        catch (...) { }
        return 1;
    } catch (...) {
        return 3;
    }
}
