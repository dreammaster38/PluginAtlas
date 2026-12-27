// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PluginAtlas.Features.ShelveAaxPlugins;
using PluginAtlas.Localization;

namespace PluginAtlas.Features.AnalyzeFolders;

public sealed partial class AnalyzeFoldersPage
{
    private readonly ProductLinkStore _linkStore = new();
    private ProductLink[] _links = [];

    private void ShowProductDetails(PluginProductRow? product)
    {
        UpdateProductPreview(product);
        ProductDetails.Children.Clear();
        DetailName.Text = product?.Name ?? UiText.Get("Xaml.SelectEntry");
        if (product is null)
        {
            ProductDetails.Children.Add(DetailText(UiText.Get("Xaml.EmptyDetails")));
            return;
        }

        foreach (var installation in product.Installations.DistinctBy(row => row.ModulePath, StringComparer.OrdinalIgnoreCase))
        {
            var card = new StackPanel { Spacing = 6 };
            card.Children.Add(DetailText($"{installation.Format} · {FormatSize(installation.SizeBytes)}", bold: true));
            card.Children.Add(DetailText(installation.ModulePath));
            card.Children.Add(PathActions(installation.ModulePath));
            if (installation.SourceFolders.Length > 0)
                card.Children.Add(DetailText(UiText.Format("SourcesDetail", installation.SourceFolders)));
            card.Children.Add(DetailText(installation.Details));
            if (installation.Format == "VST3")
            {
                var button = new Button { Content = UiText.Get("Xaml.Inspect"), IsEnabled = !_busy };
                button.Click += async (_, _) => await InspectAsync(installation);
                card.Children.Add(button);
            }
            if (ShelveAaxPluginsHandler.TargetFor(AaxMoveKind.Shelve, installation.ModulePath) is not null)
            {
                var button = new Button { Content = UiText.Get("Xaml.ShelveAax"), IsEnabled = !_busy };
                button.Click += async (_, _) => await ShelveAsync(installation.ModulePath);
                card.Children.Add(button);
            }
            if (installation.Format == "AAX" && product.Key.StartsWith("vst3:", StringComparison.OrdinalIgnoreCase))
            {
                var button = new Button { Content = UiText.Get("UnlinkProduct"), IsEnabled = !_busy };
                button.Click += (_, _) => ChangeLink(new(product.Key, installation.ModulePath), confirm: false);
                card.Children.Add(button);
            }
            ProductDetails.Children.Add(card);
        }

        if (product.Suggestions.Count == 0) return;
        ProductDetails.Children.Add(DetailText(UiText.Get("PossibleMatches"), bold: true));
        ProductDetails.Children.Add(DetailText(UiText.Get("MatchExplanation")));
        foreach (var suggestion in product.Suggestions)
        {
            var card = new StackPanel { Spacing = 6 };
            card.Children.Add(DetailText(suggestion.OtherName, bold: true));
            card.Children.Add(DetailText(suggestion.OtherPath));
            var button = new Button { Content = UiText.Get("ConfirmProductLink"), IsEnabled = !_busy };
            button.Click += (_, _) => ChangeLink(suggestion.Link, confirm: true);
            card.Children.Add(button);
            ProductDetails.Children.Add(card);
        }
    }

    private void ChangeLink(ProductLink link, bool confirm)
    {
        if (_busy) return;
        var existing = _links.Where(item => !string.Equals(item.AaxPath, link.AaxPath, StringComparison.OrdinalIgnoreCase));
        var updated = (confirm ? existing.Append(link) : existing).ToArray();
        try { _linkStore.Save(updated); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowStatus(() => UiText.Format("SettingsSaveFailed", ex.Message));
            return;
        }
        _links = updated;
        RefreshRows(link.ProductKey);
        FocusSelectedRow();
        ShowStatus(() => UiText.Get(confirm ? "ProductLinked" : "ProductUnlinked"));
    }

    private static TextBlock DetailText(string text, bool bold = false) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        IsTextSelectionEnabled = true,
        FontWeight = bold ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal
    };

    private static string FormatSize(long? bytes)
    {
        if (bytes is null) return UiText.Get("UnknownSize");
        string[] units = ["B", "KiB", "MiB", "GiB", "TiB"];
        var value = (double)bytes.Value;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return $"{value.ToString(unit == 0 ? "N0" : "0.##", CultureInfo.CurrentCulture)} {units[unit]}";
    }
}
