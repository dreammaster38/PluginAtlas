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

    // The VST3 and AAX standard folders of this computer, including the same folders on other fixed drives.
    internal static string[] DefaultScanFolders()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string[] known =
        [
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles), "VST3"),
            Path.Combine(local, "Programs", "Common", "VST3")
        ];
        var drives = DriveInfo.GetDrives().Where(drive => drive.DriveType == DriveType.Fixed && drive.IsReady)
            .Select(drive => drive.Name);
        return known.Where(Directory.Exists).Concat(StandardFolders(drives))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    internal static IEnumerable<string> StandardFolders(IEnumerable<string> drives)
    {
        // Only x64 VST3 plug-ins are supported, so the x86 VST3 folder is left out.
        string[] folders =
        [
            @"Program Files\Common Files\VST3",
            @"Program Files\Common Files\Avid\Audio\Plug-Ins",
            @"Program Files (x86)\Common Files\Avid\Audio\Plug-Ins"
        ];
        return drives.SelectMany(drive => folders.Select(folder => Path.Combine(drive, folder))).Where(Directory.Exists);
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
