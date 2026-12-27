// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Text.Json;

namespace PluginAtlas.Features.AnalyzeFolders;

internal sealed record SavedAnalysis(DateTimeOffset SavedAt, IReadOnlyList<FolderAnalysisResult> Folders,
    IReadOnlyList<ModuleChange>? Changes = null);

// Keeps the last analysis so that the table is available after a restart.
internal sealed class AnalysisStore(string path)
{
    private const int CurrentVersion = 1;
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public static AnalysisStore ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PluginAtlas", "analysis.json"));

    public SavedAnalysis? Load()
    {
        try
        {
            var document = JsonSerializer.Deserialize<Document>(File.ReadAllText(path), Options);
            return document is { Version: CurrentVersion } ? document.Analysis : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public void Save(IEnumerable<FolderAnalysisResult> folders, IReadOnlyList<ModuleChange>? changes = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var analysis = new SavedAnalysis(DateTimeOffset.Now, folders.Where(folder => folder.Error is null).ToArray(), changes);
            File.WriteAllText(temporary, JsonSerializer.Serialize(new Document(CurrentVersion, analysis), Options));
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private sealed record Document(int Version, SavedAnalysis Analysis);
}
