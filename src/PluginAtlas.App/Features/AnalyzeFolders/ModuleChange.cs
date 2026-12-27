// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Text.Json;

namespace PluginAtlas.Features.AnalyzeFolders;

internal enum ModuleChangeKind { Added, Updated, Removed }

internal sealed record ModuleChange(ModuleChangeKind Kind, string Name, string Format, string Path,
    string? PreviousVersion, string? Version)
{
    // Compares a folder with its previous analysis. A folder without one has no baseline and reports nothing.
    public static IReadOnlyList<ModuleChange> Find(FolderAnalysisResult? previous,
        IReadOnlyList<ModuleAnalysis> knownModules, FolderAnalysisResult current)
    {
        if (previous is null or { Error: not null } || current.Error is not null) return [];
        // Overlapping folders share modules, so a module may already be known from another folder.
        var known = knownModules.ToDictionary(module => module.Module.Path, StringComparer.OrdinalIgnoreCase);
        var changes = new List<ModuleChange>();
        foreach (var module in current.Modules)
        {
            if (!known.TryGetValue(module.Module.Path, out var old))
                changes.Add(Create(ModuleChangeKind.Added, module, null, VersionOf(module)));
            else if (old.Fingerprint is not null && module.Fingerprint is not null && old.Fingerprint != module.Fingerprint)
                changes.Add(Create(ModuleChangeKind.Updated, module, VersionOf(old), VersionOf(module)));
        }
        var present = current.Modules.Select(module => module.Module.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        changes.AddRange(previous.Modules.Where(module => !present.Contains(module.Module.Path))
            .Select(module => Create(ModuleChangeKind.Removed, module, VersionOf(module), null)));
        return changes;
    }

    private static ModuleChange Create(ModuleChangeKind kind, ModuleAnalysis module, string? previousVersion, string? version) =>
        new(kind, module.Plugins.Count == 1 ? module.Plugins[0].Name : module.Module.Name,
            module.Module.Format, module.Module.Path, previousVersion, version);

    private static string? VersionOf(ModuleAnalysis module)
    {
        var versions = module.Plugins.Select(plugin => plugin.Version).Where(version => version.Length > 0).Distinct().ToArray();
        return versions.Length == 0 ? null : string.Join(", ", versions);
    }
}
