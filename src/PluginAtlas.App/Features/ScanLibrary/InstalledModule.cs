namespace PluginAtlas.Features.ScanLibrary;

// A module/bundle may contain several plugin classes. These are file-system
// candidates; this feature never loads or validates plugin binaries.
public sealed class InstalledModule(string name, string format, string path)
{
    public string Name { get; } = name;
    public string Format { get; } = format;
    public string Path { get; } = path;
}
