// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using PluginAtlas.Localization;

namespace PluginAtlas.Features.AnalyzeFolders;

internal sealed record ProductLink(string ProductKey, string AaxPath);

public sealed class PluginProductRow
{
    internal PluginProductRow(string key, IReadOnlyList<PluginTableRow> installations)
    {
        Key = key;
        Installations = installations;
        Name = installations[0].Name;
        Formats = installations.Select(row => row.Format).Distinct().OrderDescending().ToArray();
        Vendor = Join(installations.Select(row => row.Vendor));
        Version = Join(installations.Select(row => row.Version));
        Kind = Join(installations.Select(row => row.Kind));
        SourceFolders = string.Join("; ", installations.Select(row => row.SourceFolders).Distinct(StringComparer.OrdinalIgnoreCase));
        ModulePath = string.Join("; ", installations.Select(row => row.ModulePath).Distinct(StringComparer.OrdinalIgnoreCase));
        InstallationStatus = string.Join(" · ", installations.Select(row => row.Status).Distinct());
    }

    public string Key { get; }
    public string Name { get; }
    public string Vendor { get; }
    public string Version { get; }
    public string Kind { get; }
    public string[] Formats { get; }
    public string Format => string.Join(" · ", Formats);
    public string SourceFolders { get; }
    public string ModulePath { get; }
    private string InstallationStatus { get; }
    public string Status => Suggestions.Count > 0
        ? $"{InstallationStatus} · {UiText.Get("PossibleMatches")}"
        : InstallationStatus;
    internal IReadOnlyList<PluginTableRow> Installations { get; }
    internal List<ProductSuggestion> Suggestions { get; } = [];

    // Screen readers read this as the name of the table row.
    public override string ToString() =>
        string.Join(", ", new[] { Name, Format, Vendor, Version, Kind, Status }.Where(value => value != "—"));

    private static string Join(IEnumerable<string> values)
    {
        var known = values.Where(value => !string.IsNullOrWhiteSpace(value) && value != "—")
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        return known.Length == 0 ? "—" : string.Join(" · ", known);
    }
}

internal sealed record ProductSuggestion(ProductLink Link, string OtherName, string OtherPath);

internal static class ProductCatalog
{
    public static IReadOnlyList<PluginProductRow> Group(IEnumerable<PluginTableRow> rows, IEnumerable<ProductLink> links)
    {
        var products = rows.GroupBy(row => row.Format == "VST3" && row.ClassId.Length > 0
                ? "vst3:" + row.ClassId : row.Format + ":" + row.ModulePath, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase);
        foreach (var link in links)
        {
            var aaxKey = "AAX:" + link.AaxPath;
            if (!link.ProductKey.StartsWith("vst3:", StringComparison.OrdinalIgnoreCase) ||
                !products.TryGetValue(link.ProductKey, out var vst) ||
                !products.Remove(aaxKey, out var aax)) continue;
            vst.AddRange(aax);
        }

        var result = products.Select(pair => new PluginProductRow(pair.Key, pair.Value)).ToArray();
        var vstProducts = result.Where(product => product.Key.StartsWith("vst3:", StringComparison.OrdinalIgnoreCase));
        var byName = vstProducts.ToLookup(product => MatchName(product.Name), StringComparer.OrdinalIgnoreCase);
        foreach (var aax in result.Where(product => product.Key.StartsWith("AAX:", StringComparison.OrdinalIgnoreCase)))
        {
            var name = MatchName(aax.Name);
            if (name.Length == 0) continue;
            foreach (var vst in byName[name])
            {
                var link = new ProductLink(vst.Key, aax.Installations[0].ModulePath);
                vst.Suggestions.Add(new(link, aax.Name, aax.ModulePath));
                aax.Suggestions.Add(new(link, vst.Name, vst.Installations[0].ModulePath));
            }
        }
        return result;
    }

    private static string MatchName(string name) =>
        string.Concat(name.Normalize().Where(char.IsLetterOrDigit));
}
