// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Diagnostics;

namespace PluginAtlas.Features.ShowWhatsNew;

internal sealed record ReleaseNotes(Version Version, IReadOnlyList<string> Lines);

/// <summary>Finds the release notes the user has not seen yet. The data folder remembers the version that was last started.</summary>
internal sealed class ShowWhatsNewHandler(string dataFolder, string changelog)
{
    private readonly string marker = Path.Combine(dataFolder, "last-version.txt");

    public static ShowWhatsNewHandler ForCurrentUser()
    {
        using var reader = new StreamReader(typeof(ShowWhatsNewHandler).Assembly.GetManifestResourceStream("CHANGELOG.md")!);
        return new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PluginAtlas"),
            reader.ReadToEnd());
    }

    /// <summary>
    /// Returns the notes since the last started version, newest first, and remembers the current one.
    /// The result is empty on the first start after a new installation.
    /// </summary>
    public IReadOnlyList<ReleaseNotes> Handle(Version current)
    {
        try
        {
            var usedBefore = Directory.Exists(dataFolder);
            var last = File.Exists(marker) && Version.TryParse(File.ReadAllText(marker), out var version) ? version : null;
            if (last == current) return [];

            // Remembered before the notes are shown, so that they never appear twice.
            Directory.CreateDirectory(dataFolder);
            File.WriteAllText(marker, current.ToString());
            if (!usedBefore) return [];
            // Versions before 1.4.0 left no marker. Which one was used is unknown, so only the current notes are shown.
            return Parse(changelog)
                .Where(notes => last is null ? notes.Version == current : notes.Version > last && notes.Version <= current)
                .OrderByDescending(notes => notes.Version).ToArray();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("The last started version is not available: {0}", error.Message);
            return [];
        }
    }

    internal static IReadOnlyList<ReleaseNotes> Parse(string changelog)
    {
        var releases = new List<ReleaseNotes>();
        List<string>? lines = null;
        foreach (var line in changelog.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.StartsWith("## "))
            {
                lines = [];
                releases.Add(new(Version.Parse(line[3..]), lines));
            }
            else lines?.Add(line);
        }
        return releases;
    }
}
