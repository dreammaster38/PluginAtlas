// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;

namespace PluginAtlas.Features.ShelveAaxPlugins;

// Starts the app a second time with administrator rights, only to move the requested plug-ins.
internal static class ElevatedAaxMove
{
    private const string Argument = "--move-aax";
    private const int CanceledByUser = 1223;

    /// <summary>Runs in the elevated process. Returns null if the app was started normally.</summary>
    public static int? Run(string[] args)
    {
        if (args.Length == 0 || args[0] != Argument) return null;
        if (args.Length != 4 || !Enum.TryParse<AaxMoveKind>(args[1], out var kind) || !Enum.IsDefined(kind)) return 2;
        try
        {
            var content = File.ReadAllBytes(args[3]);
            // The list is in a user folder. The hash makes sure that it is still the one the user has approved.
            if (Convert.ToHexString(SHA256.HashData(content)) != args[2]) return 2;
            var paths = System.Text.Encoding.UTF8.GetString(content).Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var results = ShelveAaxPluginsHandler.MoveAll(new(kind, paths));
            return results.All(result => result.Outcome == AaxMoveOutcome.Moved) ? 0 : 1;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return 2; }
    }

    /// <summary>Returns false if the user declines the Windows prompt.</summary>
    public static async Task<bool> StartAsync(ShelveAaxPluginsRequest request)
    {
        if (Environment.IsPrivilegedProcess) return true; // More rights are not available.
        var list = Path.Combine(Path.GetTempPath(), $"PluginAtlas-{Guid.NewGuid():N}.txt");
        var content = System.Text.Encoding.UTF8.GetBytes(string.Join('\n', request.Paths));
        try
        {
            await File.WriteAllBytesAsync(list, content);
            var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas" };
            foreach (var argument in new[] { Argument, request.Kind.ToString(), Convert.ToHexString(SHA256.HashData(content)), list })
                start.ArgumentList.Add(argument);
            using var process = await Task.Run(() => Process.Start(start));
            if (process is not null) await process.WaitForExitAsync();
            return true;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == CanceledByUser) { return false; }
        finally
        {
            try { File.Delete(list); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
