// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

namespace PluginAtlas.Features.AnalyzeFolders;

internal static class InstallationSize
{
    public static long? Read(string path, CancellationToken cancellationToken)
    {
        try
        {
            long total = 0;
            var pending = new Stack<string>();
            pending.Push(path);
            while (pending.TryPop(out var entry))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var attributes = File.GetAttributes(entry);
                if (attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                if (attributes.HasFlag(FileAttributes.Directory))
                {
                    foreach (var child in Directory.EnumerateFileSystemEntries(entry)) pending.Push(child);
                }
                else total += new FileInfo(entry).Length;
            }
            return total;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
