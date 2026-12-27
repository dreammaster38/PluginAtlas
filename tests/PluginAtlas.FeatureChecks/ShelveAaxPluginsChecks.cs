// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Security.Cryptography;
using System.Text;
using PluginAtlas.Features.ShelveAaxPlugins;

internal static class ShelveAaxPluginsChecks
{
    public static async Task RunAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), $"PluginAtlas-shelve-{Guid.NewGuid():N}");
        var active = Path.Combine(root, "Audio", "Plug-Ins");
        var shelf = Path.Combine(root, "Audio", "Plug-Ins (Unused)");
        var synth = Path.Combine(active, "Vendor Ä", "Synth.aaxplugin");
        var shelvedSynth = Path.Combine(shelf, "Vendor Ä", "Synth.aaxplugin");
        var binary = Path.Combine("Contents", "x64", "Synth.aaxplugin");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(synth, binary))!);
            File.WriteAllText(Path.Combine(synth, binary), "original");
            var single = Path.Combine(active, "Single.aaxplugin");
            File.WriteAllText(single, "single file");

            Check(ShelveAaxPluginsHandler.TargetFor(AaxMoveKind.Shelve, synth) == shelvedSynth &&
                ShelveAaxPluginsHandler.TargetFor(AaxMoveKind.Restore, shelvedSynth) == synth, "shelf keeps the relative path");
            Check(new[]
            {
                Path.Combine(synth, binary), active, shelvedSynth, Path.Combine(root, "Synth.aaxplugin"),
                Path.Combine(active, "Synth.vst3"), Path.Combine(active, "..", "Synth.aaxplugin"), @"Plug-Ins\Synth.aaxplugin"
            }.All(path => ShelveAaxPluginsHandler.TargetFor(AaxMoveKind.Shelve, path) is null),
                "only installed AAX plug-ins in a Plug-Ins folder can be shelved");

            var handler = new ShelveAaxPluginsHandler(_ => throw new Exception("Unexpected elevation"));
            var results = await handler.HandleAsync(new(AaxMoveKind.Shelve, [synth, single]));
            Check(results.All(result => result.Outcome == AaxMoveOutcome.Moved) && !Directory.Exists(synth) &&
                File.ReadAllText(Path.Combine(shelvedSynth, binary)) == "original" && !File.Exists(single), "shelve a bundle and a file");
            Check(ShelveAaxPluginsHandler.FindShelved([active]).Count == 2 &&
                ShelveAaxPluginsHandler.FindShelved([Path.Combine(root, "Audio"), synth]).Count == 2 &&
                ShelveAaxPluginsHandler.FindShelved([root]).Count == 0, "find shelved plug-ins without a saved list");

            Directory.CreateDirectory(synth); // An installer has put the plug-in back.
            Check((await handler.HandleAsync(new(AaxMoveKind.Restore, [shelvedSynth]))).Single().Outcome == AaxMoveOutcome.TargetExists &&
                (await handler.HandleAsync(new(AaxMoveKind.Shelve, [synth]))).Single().Outcome == AaxMoveOutcome.TargetExists &&
                File.ReadAllText(Path.Combine(shelvedSynth, binary)) == "original", "never overwrite an existing plug-in");
            Directory.Delete(synth);
            Check((await handler.HandleAsync(new(AaxMoveKind.Restore, [shelvedSynth]))).Single().Outcome == AaxMoveOutcome.Moved &&
                File.ReadAllText(Path.Combine(synth, binary)) == "original", "restore to the original location");
            Check((await handler.HandleAsync(new(AaxMoveKind.Restore, [shelvedSynth]))).Single().Outcome == AaxMoveOutcome.Missing,
                "missing plug-in");

            // A file in use blocks the move in the same way as missing rights.
            using (File.Open(Path.Combine(synth, binary), FileMode.Open, FileAccess.Read, FileShare.None))
            {
                var declined = await new ShelveAaxPluginsHandler(_ => Task.FromResult(false)).HandleAsync(new(AaxMoveKind.Shelve, [synth]));
                Check(declined.Single().Outcome == AaxMoveOutcome.ElevationDeclined, "declined administrator rights");
                var failed = await new ShelveAaxPluginsHandler(_ => Task.FromResult(true)).HandleAsync(new(AaxMoveKind.Shelve, [synth]));
                Check(failed.Single().Outcome == AaxMoveOutcome.AccessDenied && Directory.Exists(synth), "elevated move without effect is a failure");
            }

            var list = Path.Combine(root, "list.txt");
            File.WriteAllText(list, synth);
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(synth)));
            Check(ElevatedAaxMove.Run([]) is null && ElevatedAaxMove.Run(["--move-aax", "Shelve", new string('0', 64), list]) == 2 &&
                Directory.Exists(synth), "helper rejects a changed list");
            Check(ElevatedAaxMove.Run(["--move-aax", "Shelve", hash, list]) == 0 && Directory.Exists(shelvedSynth), "helper moves the approved list");
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); }
    }

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAILED: " + name);
        Console.WriteLine("PASS: " + name);
    }
}
