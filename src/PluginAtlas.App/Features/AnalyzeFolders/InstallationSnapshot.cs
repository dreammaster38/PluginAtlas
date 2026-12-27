// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Security.Cryptography;
using System.Text;

namespace PluginAtlas.Features.AnalyzeFolders;

// The fingerprint changes when any file in the installation is added, removed, renamed, resized or rewritten.
internal sealed record InstallationSnapshot(long SizeBytes, string Fingerprint)
{
    public static InstallationSnapshot? Read(string path, CancellationToken cancellationToken)
    {
        try
        {
            long total = 0;
            var files = new List<string>();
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
                else
                {
                    var file = new FileInfo(entry);
                    total += file.Length;
                    files.Add($"{Path.GetRelativePath(path, entry)}|{file.Length}|{file.LastWriteTimeUtc.Ticks}");
                }
            }
            files.Sort(StringComparer.Ordinal);
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', files)));
            return new(total, Convert.ToHexString(hash));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
