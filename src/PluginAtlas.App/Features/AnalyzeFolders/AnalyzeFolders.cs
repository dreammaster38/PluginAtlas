// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using PluginAtlas.Localization;
using PluginAtlas.Features.InspectPlugin;
using PluginAtlas.Features.ScanLibrary;

namespace PluginAtlas.Features.AnalyzeFolders;

// Previous results are reused for VST3 modules whose files have not changed since.
public sealed record AnalyzeFoldersRequest(IReadOnlyList<string> Roots, IReadOnlyList<ModuleAnalysis>? Previous = null);
public sealed record ModuleAnalysis(InstalledModule Module, IReadOnlyList<PluginClass> Plugins, string? Error,
    long? SizeBytes = null, string? Fingerprint = null);
public sealed record FolderAnalysisResult(string Root, IReadOnlyList<ModuleAnalysis> Modules,
    IReadOnlyList<string> Warnings, string? Error = null);
public sealed record FolderAnalysisProgress(string Root, string Message, FolderAnalysisResult? Completed = null);

public sealed class AnalyzeFoldersHandler(InspectPluginHandler? inspector = null)
{
    private readonly InspectPluginHandler _inspector = inspector ?? new();

    public static string NormalizeRoot(string root) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(root.Trim()));

    public async Task<IReadOnlyList<FolderAnalysisResult>> HandleAsync(AnalyzeFoldersRequest request,
        IProgress<FolderAnalysisProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        var results = new List<FolderAnalysisResult>();
        // A module reached from overlapping roots is loaded only once per run.
        var inspected = new Dictionary<string, ModuleAnalysis>(StringComparer.OrdinalIgnoreCase);
        var previous = (request.Previous ?? []).ToDictionary(module => module.Module.Path, StringComparer.OrdinalIgnoreCase);
        foreach (var root in request.Roots.Select(NormalizeRoot).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(new(root, UiText.Get("Scanning")));
            ScanLibraryResult inventory;
            try
            {
                inventory = await Task.Run(() => new ScanLibraryHandler().Handle(new(root), cancellationToken), cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                var failed = new FolderAnalysisResult(root, [], [], ex.Message);
                results.Add(failed);
                progress?.Report(new(root, UiText.Get("FolderError"), failed));
                continue;
            }

            var modules = new List<ModuleAnalysis>();
            foreach (var module in inventory.Modules)
            {
                cancellationToken.ThrowIfCancellationRequested();
                progress?.Report(new(root, $"{modules.Count + 1}/{inventory.Modules.Count}: {module.Name}"));
                if (!inspected.TryGetValue(module.Path, out var analysis))
                {
                    var snapshot = await Task.Run(() => InstallationSnapshot.Read(module.Path, cancellationToken), cancellationToken)
                        .ConfigureAwait(false);
                    // Failed modules are always tried again: the cause may lie outside their own files.
                    if (snapshot is not null && previous.TryGetValue(module.Path, out var known) &&
                        known.Error is null && known.Fingerprint == snapshot.Fingerprint)
                        analysis = known;
                    else if (module.Format == "VST3")
                    {
                        var result = await _inspector.HandleAsync(new(module.Path), cancellationToken).ConfigureAwait(false);
                        analysis = new(module, result.Plugins, result.Error, snapshot?.SizeBytes, snapshot?.Fingerprint);
                    }
                    else analysis = new(module, [], null, snapshot?.SizeBytes, snapshot?.Fingerprint);
                    inspected[module.Path] = analysis;
                }
                modules.Add(analysis);
            }
            cancellationToken.ThrowIfCancellationRequested();
            var completed = new FolderAnalysisResult(root, modules, inventory.Warnings);
            results.Add(completed);
            progress?.Report(new(root, UiText.Format("Installations", modules.Count), completed));
        }
        return results;
    }
}
