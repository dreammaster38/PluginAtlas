// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using PluginAtlas.Features.AnalyzeFolders;
using PluginAtlas.Features.InspectPlugin;
using PluginAtlas.Features.ScanLibrary;

internal static class MultiFolderChecks
{
    // Leftovers are stopped as well, because they would lock the fixture folder and hide the failed check.
    public static int StopLeftovers(string scanner)
    {
        var running = System.Diagnostics.Process.GetProcessesByName(Path.GetFileNameWithoutExtension(scanner));
        foreach (var process in running)
        {
            using (process)
            {
                process.Kill();
                process.WaitForExit();
            }
        }
        return running.Length;
    }

    public static async Task RunAsync(string scanner, string fixture, string crash, string hang)
    {
        var root = Path.Combine(Path.GetTempPath(), "PluginAtlasMultiFolderChecks", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            void Check(bool success, string name)
            {
                if (!success) throw new Exception("FAIL: " + name);
                Console.WriteLine("PASS: " + name);
            }
            var a = Path.Combine(root, "A");
            var nested = Path.Combine(a, "Nested");
            var b = Path.Combine(root, "B");
            Directory.CreateDirectory(nested);
            Directory.CreateDirectory(b);
            File.Copy(fixture, Path.Combine(a, "Multi.vst3"));
            var shared = Path.Combine(nested, "Shared.vst3");
            File.Copy(fixture, shared);
            File.Copy(fixture, Path.Combine(b, "Copy.vst3"));
            File.WriteAllText(Path.Combine(b, "Bad.vst3"), "not a plugin");
            Directory.CreateDirectory(Path.Combine(b, "Test Synth Ä.aaxplugin"));
            var inspector = new InspectPluginHandler(scanner, TimeSpan.FromMilliseconds(500));
            var handler = new AnalyzeFoldersHandler(inspector);
            var results = await handler.HandleAsync(new([a, b, nested, a + Path.DirectorySeparatorChar, Path.Combine(root, "Missing")]));
            Check(results.Count == 4 && results.Count(r => r.Error is not null) == 1,
                "duplicate roots normalized and inaccessible root does not stop other folders");
            Check(results.First(r => r.Root == b).Modules.Any(m => m.Error is not null) &&
                  results.First(r => r.Root == b).Modules.Any(m => m.Plugins.Count == 2),
                "invalid plugin recorded and remaining plugins in folder still analyzed");
            Check(ReferenceEquals(results.First(r => r.Root == a).Modules.Single(m => m.Module.Path == shared),
                  results.First(r => r.Root == nested).Modules.Single()), "overlapping roots reuse one native inspection");

            var inventoryPath = Path.Combine(root, "instrument-inventory.json");
            var inventory = new InstrumentInventory(inventoryPath);
            foreach (var result in results)
                inventory.Publish(result, [a, b, nested]);
            using (var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(inventoryPath)))
            {
                var folders = document.RootElement.GetProperty("folders").EnumerateArray().ToArray();
                Check(folders.Length == 3 && folders.SelectMany(folder => folder.GetProperty("instruments").EnumerateArray())
                    .All(plugin => plugin.GetProperty("name").GetString() == "Test Synth Ä"),
                    "the shared inventory retains analyzed roots and publishes only VST3 instruments");
                var effects = folders.SelectMany(folder => folder.GetProperty("effects").EnumerateArray())
                    .Select(plugin => plugin.GetProperty("name").GetString()).ToArray();
                Check(effects.Length == folders.Sum(folder => folder.GetProperty("instruments").GetArrayLength())
                    && !effects.Contains("Test Synth Ä"), "the shared inventory lists the effects separately");
            }

            var catalog = new AnalysisCatalog();
            foreach (var result in results) catalog.Update(result);
            var rows = catalog.GetRows();
            Check(rows.Count == 8 && rows.Count(r => r.ModulePath == shared) == 2,
                "combined table deduplicates installations while retaining both plugin classes");
            Check(rows.Where(r => r.ModulePath == shared).All(r => r.SourceFolders.Split("; ").Length == 2),
                "overlapping scan folders both appear as row sources");
            Check(rows.Any(r => r.Vendor == "Plugin Atlas Test" && r.Version == "1.2.3" && r.Kind == "Effekt") &&
                  rows.Any(r => r.Kind == "Instrument" && r.Name == "Test Synth Ä"),
                "table exposes real metadata and plugin type");
            Check(rows.Any(r => r.Format == "AAX" && r.Status == "Format erkannt") &&
                  rows.Any(r => r.Name == "Bad" && r.Status == "Fehler" && r.Details.Contains("193")),
                "unsupported format and invalid plugin have honest table statuses");

            var products = ProductCatalog.Group(rows, []);
            var synth = products.Single(p => p.Name == "Test Synth Ä" && p.Formats.Contains("VST3"));
            Check(products.Count == 4 && synth.Installations.Count == 3 && synth.Suggestions.Count == 1,
                "VST3 copies group by class ID and matching AAX remains separate");
            Check(synth.ToString().StartsWith("Test Synth Ä, VST3, Plugin Atlas Test, 2.0.0, Instrument, ") &&
                  products.Where(p => p.Formats is ["AAX"]).All(p => p.ToString().StartsWith($"{p.Name}, AAX, Format erkannt")),
                "screen readers get a readable row name");
            var link = synth.Suggestions.Single().Link;
            var linked = ProductCatalog.Group(rows, [link]);
            var linkedSynth = linked.Single(p => p.Key == synth.Key);
            Check(linked.Count == 3 && linkedSynth.Formats.Contains("AAX") && linkedSynth.Installations.Count == 4,
                "confirming a suggestion groups AAX with the selected VST3 product");
            Check(linkedSynth.Installations.Where(i => i.Format == "VST3").All(i => i.SizeBytes == new FileInfo(fixture).Length)
                && linkedSynth.Installations.Single(i => i.Format == "AAX").SizeBytes == 0,
                "installation sizes stay on their individual entries");
            var sizeBundle = Path.Combine(root, "Size.vst3");
            Directory.CreateDirectory(Path.Combine(sizeBundle, "Contents"));
            File.WriteAllBytes(Path.Combine(sizeBundle, "Contents", "data.bin"), new byte[197]);
            File.WriteAllBytes(Path.Combine(sizeBundle, "root.bin"), new byte[3]);
            Check(InstallationSnapshot.Read(sizeBundle, CancellationToken.None)?.SizeBytes == 200,
                "bundle size counts regular files recursively");

            File.Delete(Path.Combine(a, "Multi.vst3"));
            foreach (var result in await handler.HandleAsync(new([a]))) catalog.Update(result);
            Check(catalog.GetRows().Count == 6 && catalog.GetRows().Count(r => r.SourceFolders == b) == 4,
                "single-folder refresh removes stale rows only for that folder and retains others");
            catalog.Remove(a);
            Check(catalog.GetRows().Count == 6 && catalog.GetRows().Where(r => r.ModulePath == shared).All(r => r.SourceFolders == nested),
                "removing overlapping root retains shared installation and updates source column");
            catalog.Remove(nested);
            Check(catalog.GetRows().Count == 4, "removing last source removes its table rows");
            catalog.UpdateModule(new(new("Copy", "VST3", Path.Combine(b, "Copy.vst3")), [], "Synthetic rescan error"));
            Check(catalog.GetRows().Count == 3 && catalog.GetRows().Single(r => r.Name == "Copy").Status == "Fehler",
                "manual module reinspection updates the shared table");

            var stored = Path.Combine(root, "Stored");
            var bundleData = Path.Combine(stored, "Bundle.vst3", "Contents", "x86_64-win");
            Directory.CreateDirectory(bundleData);
            File.Copy(fixture, Path.Combine(bundleData, "Bundle.vst3"));
            File.Copy(fixture, Path.Combine(stored, "Single.vst3"));
            File.WriteAllText(Path.Combine(stored, "Broken.vst3"), "not a plugin");
            var storePath = Path.Combine(root, "state", "analysis.json");
            var store = new AnalysisStore(storePath);
            Check(store.Load() is null, "missing saved analysis starts empty");
            var before = new AnalysisCatalog();
            before.Update((await handler.HandleAsync(new([stored]))).Single());
            store.Save(before.Folders.Append(new(Path.Combine(root, "Missing"), [], [], "Offline")));
            var after = new AnalysisCatalog();
            var saved = store.Load();
            foreach (var folder in saved!.Folders) after.Update(folder);
            string Describe(AnalysisCatalog source) => string.Join("\n", source.GetRows()
                .Select(r => $"{r.RowKey}|{r.Name}|{r.Status}|{r.Details}|{r.SizeBytes}|{r.SourceFolders}"));
            Check(saved.Folders.Count == 1 && after.GetRows().Count == 5 && Describe(after) == Describe(before),
                "saved analysis restores the identical table and omits failed folders");

            // Without a scanner every real inspection fails, so successful modules prove reuse.
            var offline = new AnalyzeFoldersHandler(new InspectPluginHandler(Path.Combine(root, "missing.exe")));
            async Task<string[]> Reinspected() => (await offline.HandleAsync(new([stored], after.Modules))).Single()
                .Modules.Where(m => m.Error is not null).Select(m => m.Module.Name).ToArray();
            Check((await Reinspected()).SequenceEqual(["Broken"]), "unchanged modules are reused and failed ones retried");
            File.SetLastWriteTimeUtc(Path.Combine(stored, "Single.vst3"), DateTime.UtcNow.AddMinutes(1));
            Check((await Reinspected()).SequenceEqual(["Broken", "Single"]), "rewritten module is inspected again");
            File.WriteAllText(Path.Combine(bundleData, "extra.txt"), "");
            Check((await Reinspected()).SequenceEqual(["Broken", "Bundle", "Single"]), "changed bundle content is inspected again");
            File.Delete(Path.Combine(stored, "Single.vst3"));
            Check((await offline.HandleAsync(new([stored], after.Modules))).Single().Modules.Count == 2,
                "removed module does not return from the saved analysis");

            File.Copy(fixture, Path.Combine(stored, "Added.vst3"));
            var baseline = after.Folders.Single();
            var rescanned = (await handler.HandleAsync(new([stored], after.Modules))).Single();
            var changes = ModuleChange.Find(baseline, after.Modules, rescanned);
            Check(changes.Select(c => $"{c.Kind} {c.Name}").Order().SequenceEqual(["Added Added", "Removed Single", "Updated Bundle"]),
                "added, updated and removed modules are reported and unchanged ones are not");
            Check(changes.Single(c => c.Kind == ModuleChangeKind.Removed) is { PreviousVersion: not null, Version: null } &&
                changes.Single(c => c.Kind == ModuleChangeKind.Updated) is { PreviousVersion: not null, Version: not null },
                "changes keep the versions before and after");
            Check(ModuleChange.Find(rescanned, rescanned.Modules, rescanned).Count == 0 &&
                ModuleChange.Find(null, [], rescanned).Count == 0 &&
                ModuleChange.Find(baseline, after.Modules, new(stored, [], [], "Offline")).Count == 0,
                "identical, first and failed analyses report no changes");
            Check(ModuleChange.Find(new(stored, [], []), rescanned.Modules, rescanned).Count == 0,
                "modules already known from an overlapping folder are not new");
            store.Save([rescanned], changes);
            Check(store.Load()!.Changes!.SequenceEqual(changes), "changes survive reloading");
            foreach (var damaged in new[] { "{", "null", """{"version":1}""", """{"version":99,"analysis":{"savedAt":"2026-01-01T00:00:00Z","folders":[]}}""" })
            {
                File.WriteAllText(storePath, damaged);
                Check(store.Load() is null, "unusable saved analysis is ignored: " + damaged);
            }

            var exportRows = new[] { "=1+1", "<Ä 插件 😀>\u0001" }.Select((name, index) => new PluginTableRow(
                new(new("Module", "VST3", @"C:\VST3\A & B.vst3"), [], null, index == 0 ? 1572864 : null),
                new("ID", name, "Vendor", "1.10", "Audio Module Class", ["Fx"]), [@"C:\VST3"])).ToArray();
            using (var workbook = new MemoryStream())
            {
                ExcelExport.Write(workbook, exportRows);
                using var archive = new System.IO.Compression.ZipArchive(workbook);
                System.Xml.Linq.XDocument ReadPart(string name)
                {
                    using var part = archive.GetEntry(name)!.Open();
                    return System.Xml.Linq.XDocument.Load(part);
                }
                foreach (var part in archive.Entries) ReadPart(part.FullName);
                var cells = ReadPart("xl/worksheets/sheet1.xml").Descendants().Where(e => e.Name.LocalName == "c")
                    .ToDictionary(e => e.Attribute("r")!.Value, e => (Type: e.Attribute("t")?.Value, e.Value));
                Check(cells["A1"].Value == "Name" && cells["A2"] == ("inlineStr", "=1+1") && cells["A3"].Value == "<Ä 插件 😀>" &&
                    cells["D2"] == ("inlineStr", "1.10"), "Excel export keeps names and versions as text");
                Check(cells["F2"] == (null, "1.5") && !cells.ContainsKey("F3") && cells["G2"].Value == @"C:\VST3\A & B.vst3",
                    "Excel export writes sizes as numbers and leaves unknown values empty");
            }

            var failures = Path.Combine(root, "Failures");
            Directory.CreateDirectory(failures);
            File.Copy(crash, Path.Combine(failures, "A-Crash.vst3"));
            File.Copy(hang, Path.Combine(failures, "B-Hang.vst3"));
            File.Copy(fixture, Path.Combine(failures, "C-Valid.vst3"));
            var failureResult = (await handler.HandleAsync(new([failures]))).Single();
            Check(failureResult.Modules.Count == 3 && failureResult.Modules.Count(m => m.Error is not null) == 2 &&
                failureResult.Modules.Single(m => m.Module.Name == "C-Valid").Plugins.Count == 2,
                "folder analysis continues after crash and timeout");

            var slow = Path.Combine(root, "Slow");
            Directory.CreateDirectory(slow);
            File.Copy(hang, Path.Combine(slow, "Hang.vst3"));
            var retained = new AnalysisCatalog();
            retained.Update(new(slow, [new(new("Previous", "AAX", Path.Combine(slow, "Previous.aaxplugin")), [], null)], []));
            using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(1));
            var progress = new ImmediateProgress(p => { if (p.Completed is not null) retained.Update(p.Completed); });
            try
            {
                await new AnalyzeFoldersHandler(new InspectPluginHandler(scanner, TimeSpan.FromSeconds(5)))
                    .HandleAsync(new([nested, slow]), progress, cancel.Token);
                throw new Exception("Cancellation ignored");
            }
            catch (OperationCanceledException) { }
            Check(retained.GetRows().Count == 3 && retained.GetRows().Any(r => r.Name == "Previous"),
                "cancellation retains completed folders and previous snapshot of unfinished folder");
            Check(StopLeftovers(scanner) == 0,
                "multi-folder timeout/cancellation leaves no scanner processes");
            var empty = Path.Combine(root, "Empty");
            Directory.CreateDirectory(empty);
            Check((await handler.HandleAsync(new([empty]))).Single() is { Error: null, Modules.Count: 0 },
                "empty folder analysis succeeds");
        }
        finally
        {
            var expectedParent = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "PluginAtlasMultiFolderChecks"));
            if (Path.GetDirectoryName(Path.GetFullPath(root)) != expectedParent) throw new Exception("Unexpected fixture directory");
            Directory.Delete(root, recursive: true);
        }
    }

    private sealed class ImmediateProgress(Action<FolderAnalysisProgress> report) : IProgress<FolderAnalysisProgress>
    {
        public void Report(FolderAnalysisProgress value) => report(value);
    }
}
