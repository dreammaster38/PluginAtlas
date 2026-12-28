// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Diagnostics;
using Velopack;
using Velopack.Locators;
using Velopack.Sources;

namespace PluginAtlas.Features.UpdateApp;

/// <summary>
/// Fetches new versions from the GitHub releases. A downloaded version is installed by <see cref="InstallAfterExit"/>
/// or otherwise by Velopack at the next start.
/// </summary>
internal sealed class AppUpdate
{
    private UpdateManager? manager;
    private UpdateInfo? update;

    /// <summary>The installed version, or null for builds started from the source folder.</summary>
    public static Version? InstalledVersion => VelopackLocator.Current.CurrentlyInstalledVersion is { } version
        ? new(version.Major, version.Minor, version.Patch)
        : null;

    /// <summary>Downloads a newer version and returns its number, or null if there is none.</summary>
    public async Task<string?> DownloadAsync()
    {
        try
        {
            manager = new UpdateManager(new GithubSource("https://github.com/dreammaster38/PluginAtlas", null, false));
            // Builds started from the source folder are not installed and cannot be updated.
            if (!manager.IsInstalled || await manager.CheckForUpdatesAsync() is not { } found)
                return null;
            await manager.DownloadUpdatesAsync(found);
            update = found;
            return found.TargetFullRelease.Version.ToString();
        }
        catch (Exception error)
        {
            // Without a connection the app stays usable. The next start tries again.
            Trace.TraceWarning("Update check failed: {0}", error.Message);
            return null;
        }
    }

    /// <summary>Installs the downloaded version once the app has ended and starts it again. The caller has to close the app.</summary>
    public void InstallAfterExit() => manager!.WaitExitThenApplyUpdates(update!.TargetFullRelease);
}
