// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using PluginAtlas.Features.ShelveAaxPlugins;
using Velopack;

namespace PluginAtlas;

public static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        // The elevated helper must not install updates or open a window, so this comes before everything else.
        if (ElevatedAaxMove.Run(args) is { } exitCode) return exitCode;
        // Handles the install and uninstall calls of the setup and must run before WinUI starts.
        VelopackApp.Build().Run();
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(_ =>
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            new App();
        });
        return 0;
    }
}
