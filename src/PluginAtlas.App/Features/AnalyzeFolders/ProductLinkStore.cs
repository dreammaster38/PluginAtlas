// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Text.Json;

namespace PluginAtlas.Features.AnalyzeFolders;

internal sealed class ProductLinkStore
{
    private readonly string _path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PluginAtlas", "product-links.json");

    public ProductLink[] Load()
    {
        try
        {
            return (JsonSerializer.Deserialize<ProductLink[]>(File.ReadAllText(_path)) ?? [])
                .Where(link => link is not null && !string.IsNullOrWhiteSpace(link.ProductKey) &&
                    !string.IsNullOrWhiteSpace(link.AaxPath)).ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    public void Save(ProductLink[] links)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temporary = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(links));
            File.Move(temporary, _path, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
