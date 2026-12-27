// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using PluginAtlas.Localization;
using PluginAtlas.Features.InspectPlugin;

namespace PluginAtlas.Features.AnalyzeFolders;

public sealed class PluginTableRow
{
    public PluginTableRow(ModuleAnalysis analysis, PluginClass? plugin, IReadOnlyList<string> roots)
    {
        SizeBytes = analysis.SizeBytes;
        Name = plugin?.Name ?? analysis.Module.Name;
        Vendor = plugin?.Vendor ?? "—";
        Version = plugin?.Version ?? "—";
        Kind = plugin?.Kind ?? "—";
        Type = plugin?.Type ?? PluginType.Unknown;
        Format = analysis.Module.Format;
        ModulePath = analysis.Module.Path;
        ClassId = plugin?.ClassId ?? "";
        SourceFolders = string.Join("; ", roots);
        Status = analysis.Error is not null ? UiText.Get("Error") : Format == "AAX" ? UiText.Get("FormatDetected") :
            plugin is null ? UiText.Get("NoAudioClasses") : UiText.Get("Analyzed");
        Details = analysis.Error ?? (plugin is not null
            ? $"{plugin.Name}\n{plugin.Vendor} · {plugin.Version}\n{plugin.Kind}\n{string.Join(" · ", plugin.SubCategories)}\nID: {plugin.ClassId}"
            : Format == "AAX" ? UiText.Get("AaxDetails")
            : UiText.Get("NoAudioDetails"));
    }

    public long? SizeBytes { get; }
    public string Name { get; }
    public string Vendor { get; }
    public string Version { get; }
    public string Kind { get; }
    internal PluginType Type { get; }
    public string Format { get; }
    public string ModulePath { get; }
    public string ClassId { get; }
    public string SourceFolders { get; }
    public string Status { get; }
    public string Details { get; }
    public string RowKey => ModulePath + "\0" + ClassId;
}
