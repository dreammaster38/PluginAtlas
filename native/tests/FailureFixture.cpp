// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

#include <windows.h>
extern "C" __declspec(dllexport) void* GetPluginFactory() {
#ifdef FIXTURE_Hang
    Sleep(INFINITE);
#else
    TerminateProcess(GetCurrentProcess(), 42);
#endif
    return nullptr;
}
