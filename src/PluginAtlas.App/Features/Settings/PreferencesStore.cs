// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Text.Json;

namespace PluginAtlas.Features.Settings;

internal enum Appearance { System, Light, Dark }
internal sealed record Preferences(string? Language = null, Appearance Appearance = Appearance.System, string[]? ScanFolders = null);

internal sealed class PreferencesStore(string path)
{
    public static PreferencesStore ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PluginAtlas", "settings.json"));

    public static IReadOnlyList<string?> Languages { get; } = new string?[] { null, "de", "en", "fr", "es" };

    internal static string[] DefaultScanFolders()
    {
        var commonFiles = Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles);
        var commonFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86);
        var candidates = new[]
        {
            (BasePath: commonFiles, RelativePath: "VST3"),
            (BasePath: commonFiles, RelativePath: @"Avid\Audio\Plug-Ins"),
            (BasePath: commonFilesX86, RelativePath: @"Avid\Audio\Plug-Ins")
        };
        return candidates.Where(candidate => !string.IsNullOrEmpty(candidate.BasePath))
            .Select(candidate => Path.Combine(candidate.BasePath, candidate.RelativePath))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(Directory.Exists)
            .ToArray();
    }

    public Preferences Load()
    {
        try
        {
            var value = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path)) ?? new();
            return new(Languages.Contains(value.Language) ? value.Language : null,
                Enum.IsDefined(value.Appearance) ? value.Appearance : Appearance.System, value.ScanFolders);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    public void Save(Preferences preferences)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(preferences));
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
