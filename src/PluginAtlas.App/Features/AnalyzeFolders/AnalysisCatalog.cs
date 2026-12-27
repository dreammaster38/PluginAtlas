// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

namespace PluginAtlas.Features.AnalyzeFolders;

// Retains independent folder snapshots. Refreshing one root never clears another.
public sealed class AnalysisCatalog
{
    private readonly Dictionary<string, (long Revision, FolderAnalysisResult Result)> _folders = new(StringComparer.OrdinalIgnoreCase);
    private long _revision;

    public void Update(FolderAnalysisResult result) => _folders[AnalyzeFoldersHandler.NormalizeRoot(result.Root)] = (++_revision, result);
    public IReadOnlyList<FolderAnalysisResult> Folders => _folders.Values.Select(folder => folder.Result).ToArray();
    public IReadOnlyList<ModuleAnalysis> Modules => _folders.Values.OrderByDescending(folder => folder.Revision)
        .SelectMany(folder => folder.Result.Modules)
        .DistinctBy(module => module.Module.Path, StringComparer.OrdinalIgnoreCase).ToArray();
    public void Remove(string root) => _folders.Remove(AnalyzeFoldersHandler.NormalizeRoot(root));

    public void UpdateModule(ModuleAnalysis module)
    {
        foreach (var root in _folders.Keys.ToArray())
        {
            var snapshot = _folders[root].Result;
            if (!snapshot.Modules.Any(m => string.Equals(m.Module.Path, module.Module.Path, StringComparison.OrdinalIgnoreCase))) continue;
            Update(snapshot with { Modules = snapshot.Modules.Select(m =>
                string.Equals(m.Module.Path, module.Module.Path, StringComparison.OrdinalIgnoreCase) ? module : m).ToArray() });
        }
    }

    public IReadOnlyList<PluginTableRow> GetRows()
    {
        var rows = new List<PluginTableRow>();
        var modules = _folders.Values.SelectMany(folder => folder.Result.Modules.Select(module =>
            (folder.Revision, folder.Result.Root, Analysis: module)));
        foreach (var group in modules.GroupBy(m => m.Analysis.Module.Path, StringComparer.OrdinalIgnoreCase))
        {
            var latest = group.MaxBy(m => m.Revision).Analysis;
            var roots = group.Select(m => m.Root).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToArray();
            if (latest.Plugins.Count == 0) rows.Add(new(latest, null, roots));
            else foreach (var plugin in latest.Plugins) rows.Add(new(latest, plugin, roots));
        }
        return rows.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ThenBy(r => r.ModulePath, StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
