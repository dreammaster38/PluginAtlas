// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

namespace PluginAtlas.Features.ScanLibrary;

// A module/bundle may contain several plugin classes. These are file-system
// candidates; this feature never loads or validates plugin binaries.
public sealed class InstalledModule(string name, string format, string path)
{
    public string Name { get; } = name;
    public string Format { get; } = format;
    public string Path { get; } = path;
}
