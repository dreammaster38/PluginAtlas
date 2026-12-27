// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Text.Json;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PluginAtlas.Localization;

namespace PluginAtlas.Features.AnalyzeFolders;

public sealed partial class AnalyzeFoldersPage
{
    private IReadOnlyList<ModuleChange> _changes = [];
    private bool _changesOpen;

    private void ShowChanges(IReadOnlyList<ModuleChange> changes)
    {
        _changes = changes;
        int Count(ModuleChangeKind kind) => changes.Count(change => change.Kind == kind);
        ChangesButton.Content = UiText.Format("ChangesSummary", Count(ModuleChangeKind.Added),
            Count(ModuleChangeKind.Updated), Count(ModuleChangeKind.Removed));
        ChangesButton.Visibility = changes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void Changes_Click(object sender, RoutedEventArgs e)
    {
        if (_changesOpen) return;
        var content = new StackPanel { Spacing = 12 };
        foreach (var (kind, title) in new[]
        {
            (ModuleChangeKind.Added, "ChangesAdded"),
            (ModuleChangeKind.Updated, "ChangesUpdated"),
            (ModuleChangeKind.Removed, "ChangesRemoved")
        })
        {
            var changes = _changes.Where(change => change.Kind == kind)
                .OrderBy(change => change.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
            if (changes.Length == 0) continue;
            content.Children.Add(DetailText($"{UiText.Get(title)} ({changes.Length})", bold: true));
            foreach (var change in changes)
                content.Children.Add(DetailText($"{Describe(change)}\n{change.Path}"));
        }
        _changesOpen = true; // A disabled button would lose the focus.
        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                RequestedTheme = ActualTheme,
                Title = UiText.Get("ChangesTitle"),
                Content = new ScrollViewer { Content = content, Padding = new Thickness(0, 0, 16, 0) },
                CloseButtonText = UiText.Get("Close"),
                DefaultButton = ContentDialogButton.Close
            };
            dialog.Resources["ContentDialogMaxWidth"] = 720d;
            await dialog.ShowAsync();
        }
        finally { _changesOpen = false; }
    }

    private static string Describe(ModuleChange change)
    {
        var version = change.Kind == ModuleChangeKind.Updated && change.PreviousVersion != change.Version
            ? $"{change.PreviousVersion ?? "—"} → {change.Version ?? "—"}"
            : change.Version ?? change.PreviousVersion;
        return string.Join(" · ", new[] { change.Name, change.Format, version }.Where(part => !string.IsNullOrEmpty(part)));
    }
}
