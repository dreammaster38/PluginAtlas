// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using PluginAtlas.Features.ScanLibrary;

namespace PluginAtlas.Features.ShelveAaxPlugins;

public enum AaxMoveKind { Shelve, Restore }
public enum AaxMoveOutcome { Moved, TargetExists, Missing, Unsupported, AccessDenied, ElevationDeclined, Failed }
public sealed record ShelveAaxPluginsRequest(AaxMoveKind Kind, IReadOnlyList<string> Paths);
public sealed record AaxMoveResult(string Path, AaxMoveOutcome Outcome, string? Error = null);

// Moves AAX plug-ins between "Plug-Ins", which Pro Tools loads, and "Plug-Ins (Unused)" next to it, which it ignores.
// The path below these folders stays the same, so the original location needs no separate record.
// The elevate function runs the request with administrator rights and returns false if the user declines.
public sealed class ShelveAaxPluginsHandler(Func<ShelveAaxPluginsRequest, Task<bool>>? elevate = null)
{
    private const string ActiveFolder = "Plug-Ins";
    private const string ShelfFolder = "Plug-Ins (Unused)";
    private const string Extension = ".aaxplugin";
    private const int AccessDenied = unchecked((int)0x80070005);

    public async Task<IReadOnlyList<AaxMoveResult>> HandleAsync(ShelveAaxPluginsRequest request)
    {
        var results = await Task.Run(() => MoveAll(request));
        var denied = results.Where(result => result.Outcome == AaxMoveOutcome.AccessDenied)
            .Select(result => result.Path).ToArray();
        if (denied.Length == 0 || elevate is null) return results;

        var approved = await elevate(request with { Paths = denied });
        return results.Select(result =>
        {
            if (result.Outcome != AaxMoveOutcome.AccessDenied) return result;
            if (!approved) return new(result.Path, AaxMoveOutcome.ElevationDeclined);
            // The file system shows what the elevated process has done.
            var moved = !Path.Exists(result.Path) && Path.Exists(TargetFor(request.Kind, result.Path));
            return moved ? new(result.Path, AaxMoveOutcome.Moved) : result;
        }).ToArray();
    }

    internal static IReadOnlyList<AaxMoveResult> MoveAll(ShelveAaxPluginsRequest request) =>
        request.Paths.Distinct(StringComparer.OrdinalIgnoreCase).Select(path => Move(request.Kind, path)).ToArray();

    /// <summary>Returns the new location, or null if the path is not a plug-in in the matching folder.</summary>
    public static string? TargetFor(AaxMoveKind kind, string path)
    {
        if (!Path.IsPathFullyQualified(path)) return null;
        var (from, to) = kind == AaxMoveKind.Shelve ? (ActiveFolder, ShelfFolder) : (ShelfFolder, ActiveFolder);
        var segments = Path.GetFullPath(path).Split(Path.DirectorySeparatorChar);
        // The outermost folder counts: a shelf inside another "Plug-Ins" folder would still be loaded.
        var index = Array.FindIndex(segments, segment => segment.Equals(from, StringComparison.OrdinalIgnoreCase));
        if (index < 0 || index == segments.Length - 1 || !IsPlugin(segments[^1])) return null;
        if (segments[..^1].Any(IsPlugin)) return null; // The file inside a bundle is not an installation.
        segments[index] = to;
        return string.Join(Path.DirectorySeparatorChar, segments);
    }

    /// <summary>Finds the shelved plug-ins that belong to the given scan folders and plug-in paths.</summary>
    public static IReadOnlyList<InstalledModule> FindShelved(IEnumerable<string> knownPaths)
    {
        var modules = new List<InstalledModule>();
        foreach (var shelf in knownPaths.Select(ShelfFor).Distinct(StringComparer.OrdinalIgnoreCase).Where(Directory.Exists))
            modules.AddRange(new ScanLibraryHandler().Handle(new(shelf)).Modules
                .Where(module => TargetFor(AaxMoveKind.Restore, module.Path) is not null));
        return modules.DistinctBy(module => module.Path, StringComparer.OrdinalIgnoreCase)
            .OrderBy(module => module.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static string ShelfFor(string path)
    {
        var segments = Path.GetFullPath(path).Split(Path.DirectorySeparatorChar);
        var index = Array.FindIndex(segments, segment => segment.Equals(ActiveFolder, StringComparison.OrdinalIgnoreCase) ||
            segment.Equals(ShelfFolder, StringComparison.OrdinalIgnoreCase));
        return index < 0
            ? Path.Combine(path, ShelfFolder)
            : string.Join(Path.DirectorySeparatorChar, segments[..index].Append(ShelfFolder));
    }

    private static bool IsPlugin(string name) => name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);

    private static AaxMoveResult Move(AaxMoveKind kind, string path)
    {
        if (TargetFor(kind, path) is not { } target) return new(path, AaxMoveOutcome.Unsupported);
        path = Path.GetFullPath(path);
        try
        {
            if (!Path.Exists(path)) return new(path, AaxMoveOutcome.Missing);
            if (Path.Exists(target)) return new(path, AaxMoveOutcome.TargetExists);
            if (ContainsLink(path) || ContainsLink(target)) return new(path, AaxMoveOutcome.Unsupported);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            // Both folders are on the same drive, so this renames the plug-in instead of copying it.
            if (Directory.Exists(path)) Directory.Move(path, target);
            else File.Move(path, target);
            return new(path, AaxMoveOutcome.Moved);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            var denied = ex is UnauthorizedAccessException || ex.HResult == AccessDenied;
            return new(path, denied ? AaxMoveOutcome.AccessDenied : AaxMoveOutcome.Failed, ex.Message);
        }
    }

    // A link could lead to another drive or to a folder that Pro Tools still loads.
    private static bool ContainsLink(string path)
    {
        for (var current = path; current is not null; current = Path.GetDirectoryName(current))
            if (Path.Exists(current) && Path.GetDirectoryName(current) is not null &&
                (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) return true;
        return false;
    }
}
