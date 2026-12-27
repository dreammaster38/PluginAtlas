// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using PluginAtlas.Localization;

namespace PluginAtlas.Features.ShelveAaxPlugins;

internal sealed record AaxCandidate(string Name, string Path, string Detail, bool HasVst3 = true);

internal static class ShelveAaxPluginsDialog
{
    /// <summary>Lets the user choose plug-ins. Returns an empty list if the user cancels.</summary>
    public static async Task<IReadOnlyList<string>> ChooseAsync(FrameworkElement owner, AaxMoveKind kind,
        IReadOnlyList<AaxCandidate> candidates, string? preselected = null)
    {
        var shelve = kind == AaxMoveKind.Shelve;
        var dialog = Create(owner, UiText.Get(shelve ? "ShelveTitle" : "RestoreTitle"));
        if (candidates.Count == 0)
        {
            dialog.Content = Text(UiText.Get(shelve ? "ShelveNone" : "RestoreNone"));
            await dialog.ShowAsync();
            return [];
        }

        var list = new ListView { SelectionMode = ListViewSelectionMode.Multiple, MaxHeight = 320 };
        AutomationProperties.SetAutomationId(list, "AaxCandidates");
        AutomationProperties.SetName(list, dialog.Title as string);
        foreach (var candidate in candidates)
        {
            var item = new ListViewItem
            {
                Tag = candidate,
                Padding = new Thickness(8),
                Content = new StackPanel
                {
                    Children = { Text(candidate.Name, bold: true), Text(candidate.Detail), Text(candidate.Path, small: true) }
                }
            };
            AutomationProperties.SetName(item, $"{candidate.Name}, {candidate.Detail}");
            list.Items.Add(item);
        }

        var all = new CheckBox { Content = UiText.Get("SelectAll") };
        AutomationProperties.SetAutomationId(all, "SelectAllAax");
        all.Click += (_, _) =>
        {
            if (all.IsChecked == true) list.SelectAll();
            else list.SelectedItems.Clear();
        };
        var warning = new InfoBar { Severity = InfoBarSeverity.Warning, IsClosable = false };

        IEnumerable<AaxCandidate> Selected() => list.SelectedItems.Cast<ListViewItem>().Select(item => (AaxCandidate)item.Tag);
        void Update()
        {
            var count = list.SelectedItems.Count;
            var unmatched = Selected().Count(candidate => !candidate.HasVst3);
            all.IsChecked = count == 0 ? false : count == candidates.Count ? true : null;
            dialog.PrimaryButtonText = UiText.Format(shelve ? "ShelveAction" : "RestoreAction", count);
            dialog.IsPrimaryButtonEnabled = count > 0;
            var message = UiText.Format("ShelveWarning", unmatched);
            var changed = warning.IsOpen && unmatched > 0 && warning.Message != message;
            warning.Message = message;
            warning.IsOpen = unmatched > 0;
            // The InfoBar announces itself only when it opens.
            if (changed) FrameworkElementAutomationPeer.CreatePeerForElement(list)?.RaiseNotificationEvent(
                AutomationNotificationKind.Other, AutomationNotificationProcessing.ImportantMostRecent, message, "ShelveWarning");
        }
        list.SelectionChanged += (_, _) => Update();
        if (preselected is not null)
            foreach (var item in list.Items.Cast<ListViewItem>().Where(item => ((AaxCandidate)item.Tag).Path == preselected))
                list.SelectedItems.Add(item);
        Update();

        dialog.CloseButtonText = UiText.Get("Xaml.Cancel");
        dialog.Content = new StackPanel
        {
            Spacing = 12,
            Children = { Text(UiText.Get(shelve ? "ShelveExplanation" : "RestoreExplanation")), all, list, warning }
        };
        return await dialog.ShowAsync() == ContentDialogResult.Primary
            ? Selected().Select(candidate => candidate.Path).ToArray()
            : [];
    }

    public static async Task ShowFailuresAsync(FrameworkElement owner, IReadOnlyList<AaxMoveResult> failures)
    {
        var content = new StackPanel { Spacing = 12, Padding = new Thickness(0, 0, 16, 0) };
        foreach (var failure in failures)
            content.Children.Add(Text($"{failure.Path}\n{Describe(failure)}"));
        var dialog = Create(owner, UiText.Get("MoveFailedTitle"));
        dialog.Content = new ScrollViewer { Content = content };
        await dialog.ShowAsync();
    }

    private static string Describe(AaxMoveResult result) => result.Outcome switch
    {
        AaxMoveOutcome.TargetExists => UiText.Get("MoveTargetExists"),
        AaxMoveOutcome.Missing => UiText.Get("MoveMissing"),
        AaxMoveOutcome.Unsupported => UiText.Get("MoveUnsupported"),
        AaxMoveOutcome.AccessDenied => UiText.Get("MoveDenied"),
        AaxMoveOutcome.ElevationDeclined => UiText.Get("MoveDeclined"),
        _ => result.Error ?? ""
    };

    private static ContentDialog Create(FrameworkElement owner, string title)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = owner.XamlRoot,
            RequestedTheme = owner.ActualTheme,
            Title = title,
            CloseButtonText = UiText.Get("Close"),
            DefaultButton = ContentDialogButton.Close
        };
        dialog.Resources["ContentDialogMaxWidth"] = 720d;
        return dialog;
    }

    private static TextBlock Text(string text, bool bold = false, bool small = false) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        FontSize = small ? 12 : 14,
        FontWeight = bold ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal
    };
}
