// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;

namespace PluginAtlas.Features.ShowWhatsNew;

/// <summary>Shows release notes. The dialog is always in English, like the notes themselves.</summary>
internal static class WhatsNewDialog
{
    public static async Task ShowAsync(FrameworkElement owner, IReadOnlyList<ReleaseNotes> releases)
    {
        var content = new StackPanel { Spacing = 12, Padding = new Thickness(0, 0, 16, 0) };
        foreach (var release in releases)
        {
            var heading = new TextBlock
            {
                Text = $"Version {release.Version}",
                Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"]
            };
            AutomationProperties.SetHeadingLevel(heading, AutomationHeadingLevel.Level2);
            content.Children.Add(heading);
            foreach (var line in release.Lines) content.Children.Add(Line(line));
        }

        var dialog = new ContentDialog
        {
            XamlRoot = owner.XamlRoot,
            RequestedTheme = owner.ActualTheme,
            Language = "en-US",
            Title = "What's new in Plugin Atlas",
            Content = new ScrollViewer { Content = content },
            CloseButtonText = "Close",
            DefaultButton = ContentDialogButton.Close
        };
        dialog.Resources["ContentDialogMaxWidth"] = 720d;
        await dialog.ShowAsync();
    }

    private static UIElement Line(string line)
    {
        var isItem = line.StartsWith("- ");
        var text = new TextBlock { TextWrapping = TextWrapping.Wrap };
        // Every second part was enclosed in **.
        var parts = (isItem ? line[2..] : line).Split("**");
        for (var i = 0; i < parts.Length; i++)
            text.Inlines.Add(new Run { Text = parts[i], FontWeight = i % 2 == 1 ? FontWeights.SemiBold : FontWeights.Normal });
        if (!isItem) return text;

        var bullet = new TextBlock { Text = "•" };
        AutomationProperties.SetAccessibilityView(bullet, AccessibilityView.Raw);
        Grid.SetColumn(text, 1);
        return new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions = { new() { Width = GridLength.Auto }, new() },
            Children = { bullet, text }
        };
    }
}
