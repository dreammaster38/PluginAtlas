// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using PluginAtlas.Localization;
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using PluginAtlas.Features.InspectPlugin;
using PluginAtlas.Features.ScanLibrary;

namespace PluginAtlas.Features.AnalyzeFolders;

public sealed partial class AnalyzeFoldersPage : Page
{
    public ObservableCollection<FolderEntry> Folders { get; } = [];
    public ObservableCollection<PluginProductRow> VisibleRows { get; } = [];
    private readonly AnalysisCatalog _catalog = new();
    private readonly AnalyzeFoldersHandler _handler = new();
    private readonly InspectPluginHandler _inspector = new();
    private readonly InstrumentInventory _instrumentInventory = InstrumentInventory.ForCurrentUser();
    private readonly AnalysisStore _store = AnalysisStore.ForCurrentUser();
    private readonly Dictionary<string, FolderAnalysisResult> _saved = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<PluginProductRow> _rows = [];
    private CancellationTokenSource? _operation;
    private bool _ready;
    private bool _busy;
    private bool _refreshing;
    private Func<string>? _status;
    private long _runId;

    public AnalyzeFoldersPage()
    {
        InitializeComponent();
        FormatFilter.Items.Insert(0, UiText.Get("AllFormats"));
        FormatFilter.SelectedIndex = 0;
        UiText.LanguageChanged += UpdateLanguage;
        DataContext = this;
        _ready = true;
        _links = _linkStore.Load();
        if (_store.Load() is { Folders.Count: > 0 } saved)
        {
            foreach (var folder in saved.Folders) _saved[folder.Root] = folder;
            ShowStatus(() => UiText.Format("AnalysisRestored", saved.SavedAt.LocalDateTime));
            ShowChanges(saved.Changes ?? []);
        }
        InitializeTableColumns();
        ApplyFilter();
        Unloaded += (_, _) => _operation?.Cancel();
        RefreshControls();
    }

    private void ShowStatus(Func<string> text, bool announce = true)
    {
        _status = text;
        Status.Text = text();
        if (announce) FrameworkElementAutomationPeer.CreatePeerForElement(Status)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private void UpdateLanguage()
    {
        _ready = false;
        var format = FormatFilter.SelectedIndex;
        FormatFilter.Items[0] = UiText.Get("AllFormats");
        FormatFilter.SelectedIndex = format;
        _ready = true;
        UpdateColumnTexts();
        if (_status is not null) Status.Text = _status();
        ShowChanges(_changes);
        RefreshRows();
    }

    internal void UpdateScanFolders(IReadOnlyList<string> paths)
    {
        var selected = FolderChoice.SelectedItem as FolderEntry;
        var configured = paths.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var removedFolders = Folders.Where(folder => !configured.Contains(folder.Path)).ToArray();
        foreach (var removed in removedFolders)
        {
            Folders.Remove(removed);
            _catalog.Remove(removed.Path);
        }

        var existing = Folders.Select(folder => folder.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var path in paths.Where(existing.Add))
        {
            var folder = new FolderEntry(path);
            Folders.Add(folder);
            if (!_saved.Remove(AnalyzeFoldersHandler.NormalizeRoot(path), out var result)) continue;
            _catalog.Update(result);
            folder.Status = Summarize(result);
        }
        if (removedFolders.Length > 0 && SaveAnalysis() is { } error) Warnings.Text = error;

        FolderChoice.SelectedItem = selected is not null && Folders.Contains(selected) ? selected : Folders.FirstOrDefault();
        RefreshRows();
    }

    private static string Summarize(FolderAnalysisResult result) => UiText.Format("FolderSummary",
        result.Modules.Count, result.Modules.Count(module => module.Error is not null), result.Warnings.Count);

    private string? SaveAnalysis()
    {
        try
        {
            _store.Save(_catalog.Folders, _changes);
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return UiText.Format("SaveAnalysisFailed", error.Message);
        }
    }

    private async void AnalyzeFolder_Click(object sender, RoutedEventArgs e)
    {
        if (FolderChoice.SelectedItem is FolderEntry folder) await AnalyzeAsync(new[] { folder }, trigger: AnalyzeFolderButton);
    }

    private async void AnalyzeAll_Click(object sender, RoutedEventArgs e) => await AnalyzeAsync(Folders.ToArray(), trigger: AnalyzeAllButton);

    private async Task AnalyzeAsync(IReadOnlyList<FolderEntry> folders, bool announce = true, Button? trigger = null)
    {
        if (_busy || folders.Count == 0) return;
        using var cancellation = new CancellationTokenSource();
        _operation = cancellation;
        var runId = ++_runId;
        SetBusy(true);
        if (trigger is not null) CancelButton.Focus(FocusState.Programmatic);
        Warnings.Text = "";
        var warnings = new List<string>();
        var completed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var failures = 0;
        var previousFolders = _catalog.Folders.ToDictionary(result => result.Root, StringComparer.OrdinalIgnoreCase);
        var previousModules = _catalog.Modules;
        IReadOnlyList<ModuleChange> changes = [];
        foreach (var folder in folders) folder.Status = UiText.Get("Queued");
        ShowStatus(() => UiText.Get("Scanning"), announce);

        void Accept(FolderAnalysisResult result)
        {
            if (!completed.Add(result.Root)) return;
            var folder = folders.First(f => string.Equals(f.Path, result.Root, StringComparison.OrdinalIgnoreCase));
            if (!Folders.Contains(folder)) return;
            _catalog.Update(result);
            changes = changes.Concat(ModuleChange.Find(previousFolders.GetValueOrDefault(result.Root), previousModules, result))
                .DistinctBy(change => change.Path, StringComparer.OrdinalIgnoreCase).ToArray();
            ShowChanges(changes);
            folder.Status = result.Error is not null ? UiText.Format("ErrorDetail", result.Error) :
                Summarize(result);
            if (SaveAnalysis() is { } saveError) warnings.Add(saveError);
            if (result.Error is not null) { failures++; warnings.Add($"{result.Root}: {result.Error}"); }
            try { _instrumentInventory.Publish(result, Folders.Select(item => item.Path)); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                warnings.Add($"Composer Atlas: {error.Message}");
            }
            warnings.AddRange(result.Warnings);
            Warnings.Text = string.Join("\n", warnings.Take(3));
            if (warnings.Count > 3) Warnings.Text += "\n" + UiText.Format("MoreWarnings", warnings.Count - 3);
            RefreshRows();
        }

        var progress = new Progress<FolderAnalysisProgress>(update =>
        {
            if (runId != _runId) return;
            var folder = folders.First(f => string.Equals(f.Path, update.Root, StringComparison.OrdinalIgnoreCase));
            if (update.Completed is not null) Accept(update.Completed);
            else folder.Status = update.Message;
            // Screen readers announce only the start and the result, not every plug-in.
            ShowStatus(() => UiText.Format("BatchProgress", completed.Count, folders.Count, update.Message), announce: false);
        });
        try
        {
            var results = await _handler.HandleAsync(new(folders.Select(f => f.Path).ToArray(), previousModules), progress, cancellation.Token);
            foreach (var result in results) Accept(result);
            ShowStatus(() => UiText.Format("BatchDone", completed.Count, failures), announce);
        }
        catch (OperationCanceledException)
        {
            ShowStatus(() => UiText.Get("BatchCanceled"));
            foreach (var folder in folders.Where(f => !completed.Contains(f.Path))) folder.Status = UiText.Get("FolderCanceled");
        }
        catch (Exception ex) { ShowStatus(() => UiText.Format("AnalysisFailed", ex.Message)); }
        finally
        {
            ++_runId; // Ignore already queued progress from this run.
            _operation = null;
            // The user may have moved on to another control during the analysis.
            var returnFocus = CancelButton.FocusState != FocusState.Unfocused;
            SetBusy(false);
            if (returnFocus) trigger?.Focus(FocusState.Programmatic);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => _operation?.Cancel();

    private void SetBusy(bool busy)
    {
        _busy = busy;
        FolderEditor.IsEnabled = !busy;
        CancelButton.IsEnabled = busy;
        ScanProgress.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        RefreshControls();
        ShowProductDetails(ModuleList.SelectedItem as PluginProductRow);
    }

    private void RefreshControls()
    {
        AnalyzeFolderButton.IsEnabled = !_busy && FolderChoice.SelectedItem is FolderEntry;
        AnalyzeAllButton.IsEnabled = !_busy && Folders.Count > 0;
        ExportButton.IsEnabled = !_busy && VisibleRows.Count > 0;
        AaxButton.IsEnabled = !_busy;

    }

    private void FolderChoice_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_ready) RefreshControls();
    }

    private void Filter_Changed(object sender, TextChangedEventArgs e) => ApplyFilter();
    private void Format_Changed(object sender, SelectionChangedEventArgs e) => ApplyFilter();
    private void RefreshRows(string? selection = null)
    {
        _rows = ProductCatalog.Group(_catalog.GetRows(), _links);
        ApplyFilter(selection);
    }

    private void ApplyFilter(string? preferredSelection = null)
    {
        if (!_ready) return;
        var selection = preferredSelection ?? (ModuleList.SelectedItem as PluginProductRow)?.Key;
        _refreshing = true;
        try
        {
            VisibleRows.Clear();
            foreach (var row in QueryRows()) VisibleRows.Add(row);
            ModuleList.SelectedItem = VisibleRows.FirstOrDefault(r => string.Equals(r.Key, selection, StringComparison.OrdinalIgnoreCase));
        }
        finally { _refreshing = false; }
        Summary.Text = UiText.Format("ResultsSummary", VisibleRows.Count, _rows.Count, _rows.SelectMany(r => r.Installations).Select(i => i.ModulePath).Distinct(StringComparer.OrdinalIgnoreCase).Count(), Folders.Count);
        RefreshControls();
        ShowSelection();
    }

    private void Module_Selected(object sender, SelectionChangedEventArgs e) { if (_ready && !_refreshing) ShowSelection(); }

    private void ShowSelection() => ShowProductDetails(ModuleList.SelectedItem as PluginProductRow);

    private async Task InspectAsync(PluginTableRow row)
    {
        if (_busy || row.Format != "VST3") return;
        using var cancellation = new CancellationTokenSource();
        _operation = cancellation;
        SetBusy(true);
        CancelButton.Focus(FocusState.Programmatic);
        ShowStatus(() => UiText.Get("Reanalyzing"));
        try
        {
            var snapshot = await Task.Run(() => InstallationSnapshot.Read(row.ModulePath, cancellation.Token), cancellation.Token);
            var result = await _inspector.HandleAsync(new(row.ModulePath), cancellation.Token);
            _catalog.UpdateModule(new(new(Path.GetFileNameWithoutExtension(row.ModulePath), row.Format, row.ModulePath), result.Plugins, result.Error,
                snapshot?.SizeBytes, snapshot?.Fingerprint));
            if (SaveAnalysis() is { } saveError) Warnings.Text = saveError;
            RefreshRows();
            ShowStatus(() => result.Error is null ? UiText.Get("ReanalysisDone") : UiText.Format("PluginError", result.Error));
        }
        catch (OperationCanceledException) { ShowSelection(); ShowStatus(() => UiText.Get("PluginCanceled")); }
        finally
        {
            _operation = null;
            var returnFocus = CancelButton.FocusState != FocusState.Unfocused;
            SetBusy(false);
            if (returnFocus) FocusSelectedRow();
        }
    }

    // The details are rebuilt after each action, so their buttons cannot keep the focus.
    private void FocusSelectedRow()
    {
        if (ModuleList.SelectedItem is not { } selected)
        {
            Search.Focus(FocusState.Programmatic);
            return;
        }
        ModuleList.ScrollIntoView(selected);
        ModuleList.UpdateLayout(); // Creates the row if the table has just been filled again.
        (ModuleList.ContainerFromItem(selected) as Control ?? ModuleList).Focus(FocusState.Programmatic);
    }
}



