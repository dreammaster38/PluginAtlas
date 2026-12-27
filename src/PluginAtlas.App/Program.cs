using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Velopack;

namespace PluginAtlas;

public static class Program
{
    [STAThread]
    private static void Main()
    {
        // Handles the install and uninstall calls of the setup and must run before WinUI starts.
        VelopackApp.Build().Run();
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(_ =>
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            new App();
        });
    }
}
