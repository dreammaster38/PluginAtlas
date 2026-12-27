// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Text.Json;
using PluginAtlas.Features.InspectPlugin;

namespace PluginAtlas.Features.AnalyzeFolders;

internal sealed class InstrumentInventory(string path)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static InstrumentInventory ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PluginAtlas", "instrument-inventory.json"));

    public void Publish(FolderAnalysisResult result, IEnumerable<string> configuredFolders)
    {
        if (result.Error is not null)
            return;
        var configured = configuredFolders.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var roots = Read().Where(folder => configured.Contains(folder.Root)
            && !string.Equals(folder.Root, result.Root, StringComparison.OrdinalIgnoreCase)).ToList();
        Entry[] Entries(PluginType type) => result.Modules.Where(module => module.Error is null && module.Module.Format == "VST3")
            .SelectMany(module => module.Plugins.Where(plugin => plugin.Type == type)
                .Select(plugin => new Entry(plugin.ClassId, plugin.Name, plugin.Vendor, plugin.Version, module.Module.Path)))
            .ToArray();
        // Older versions of Composer Atlas treat every entry of "instruments" as an instrument, so effects have a list of their own.
        roots.Add(new(result.Root, Entries(PluginType.Instrument), Entries(PluginType.Effect)));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(new Document(1, roots.ToArray()), Options));
            File.Move(temporary, path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    private Folder[] Read()
    {
        try
        {
            var inventory = JsonSerializer.Deserialize<Document>(File.ReadAllText(path), Options);
            return inventory is { ProtocolVersion: 1 } ? inventory.Folders : [];
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException or JsonException)
        {
            return [];
        }
    }

    private sealed record Document(int ProtocolVersion, Folder[] Folders);
    private sealed record Folder(string Root, Entry[] Instruments, Entry[]? Effects = null);
    private sealed record Entry(string ClassId, string Name, string Vendor, string Version, string ModulePath);
}
