// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using Microsoft.UI.Xaml;
using PluginAtlas.Features.ShelveAaxPlugins;
using PluginAtlas.Localization;

namespace PluginAtlas.Features.AnalyzeFolders;

public sealed partial class AnalyzeFoldersPage
{
    private readonly ShelveAaxPluginsHandler _shelve = new(ElevatedAaxMove.StartAsync);

    private async void Shelve_Click(object sender, RoutedEventArgs e) => await ShelveAsync();

    private async Task ShelveAsync(string? preselected = null)
    {
        if (_busy) return;
        // Offers the plug-ins in the table, so that search and filters apply here as well.
        var candidates = VisibleRows.SelectMany(product => product.Installations
                .Where(row => ShelveAaxPluginsHandler.TargetFor(AaxMoveKind.Shelve, row.ModulePath) is not null)
                .Select(row => CreateCandidate(product, row)))
            .OrderBy(candidate => candidate.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        await MoveAaxAsync(AaxMoveKind.Shelve, candidates, preselected);
    }

    private async void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        var known = Folders.Select(folder => folder.Path).Concat(_catalog.Modules.Select(module => module.Module.Path)).ToArray();
        try
        {
            var shelved = await Task.Run(() => ShelveAaxPluginsHandler.FindShelved(known));
            await MoveAaxAsync(AaxMoveKind.Restore,
                shelved.Select(module => new AaxCandidate(module.Name, module.Path, module.Format)).ToArray());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { ShowStatus(() => ex.Message); }
    }

    private static AaxCandidate CreateCandidate(PluginProductRow product, PluginTableRow row)
    {
        var linked = product.Formats.Contains("VST3");
        var match = linked ? UiText.Get("Vst3Linked") :
            UiText.Get(product.Suggestions.Count > 0 ? "Vst3Suggested" : "Vst3Missing");
        return new(row.Name, row.ModulePath, $"{FormatSize(row.SizeBytes)} · {match}", linked);
    }

    private async Task MoveAaxAsync(AaxMoveKind kind, IReadOnlyList<AaxCandidate> candidates, string? preselected = null)
    {
        if (_busy) return;
        await ChooseAndMoveAaxAsync(kind, candidates, preselected);
        // The button that opened the dialog was disabled or replaced meanwhile and has lost the focus.
        if (preselected is not null && ModuleList.SelectedItem is not null) ModuleList.Focus(FocusState.Programmatic);
        else AaxButton.Focus(FocusState.Programmatic);
    }

    private async Task ChooseAndMoveAaxAsync(AaxMoveKind kind, IReadOnlyList<AaxCandidate> candidates, string? preselected)
    {
        SetBusy(true);
        CancelButton.IsEnabled = false; // Moving takes only a moment and cannot be interrupted.
        IReadOnlyList<AaxMoveResult> results = [];
        try
        {
            var paths = await ShelveAaxPluginsDialog.ChooseAsync(this, kind, candidates, preselected);
            if (paths.Count == 0) return;
            results = await _shelve.HandleAsync(new(kind, paths));
        }
        catch (Exception ex)
        {
            ShowStatus(() => UiText.Format("MoveError", ex.Message));
            return;
        }
        finally { SetBusy(false); }

        var moved = results.Where(result => result.Outcome == AaxMoveOutcome.Moved).ToArray();
        var failures = results.Except(moved).ToArray();
        // The affected folders are read again, so the table and the list of changes match the disk.
        var changed = moved.SelectMany(result => new[] { result.Path, ShelveAaxPluginsHandler.TargetFor(kind, result.Path)! }).ToArray();
        await AnalyzeAsync(Folders.Where(folder => changed.Any(path => path.StartsWith(
            AnalyzeFoldersHandler.NormalizeRoot(folder.Path) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))).ToArray(), announce: false);
        ShowStatus(() => UiText.Format(kind == AaxMoveKind.Shelve ? "ShelveDone" : "RestoreDone", moved.Length, failures.Length));
        if (failures.Length > 0) await ShelveAaxPluginsDialog.ShowFailuresAsync(this, failures);
    }
}
