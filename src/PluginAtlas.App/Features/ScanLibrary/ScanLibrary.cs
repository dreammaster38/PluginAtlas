// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using PluginAtlas.Localization;
namespace PluginAtlas.Features.ScanLibrary;

public sealed record ScanLibraryRequest(string Root);
public sealed record ScanLibraryResult(IReadOnlyList<InstalledModule> Modules, IReadOnlyList<string> Warnings);

public sealed class ScanLibraryHandler
{
    public ScanLibraryResult Handle(ScanLibraryRequest request, CancellationToken cancellationToken = default)
    {
        var root = System.IO.Path.GetFullPath(request.Root);
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException(UiText.Format("MissingFolder", root));
        var modules = new List<InstalledModule>();
        var warnings = new List<string>();
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.TryPop(out var path))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var attributes = File.GetAttributes(path);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    warnings.Add(UiText.Format("SkippedLink", path));
                    continue;
                }
                var format = System.IO.Path.GetExtension(path).ToLowerInvariant() switch
                {
                    ".vst3" => "VST3", ".aaxplugin" => "AAX", _ => null
                };
                if (format is not null)
                {
                    modules.Add(new(System.IO.Path.GetFileNameWithoutExtension(path), format, path));
                    continue; // Bundle contents are not separate installations.
                }
                if ((attributes & FileAttributes.Directory) != 0)
                    foreach (var child in Directory.GetFileSystemEntries(path))
                        pending.Push(child);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                warnings.Add($"{path}: {ex.Message}");
            }
        }
        return new(modules.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToArray(), warnings);
    }
}

