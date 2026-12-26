using PluginAtlas.Localization;
using System.ComponentModel;

namespace PluginAtlas.Features.AnalyzeFolders;

public sealed class FolderEntry(string path) : INotifyPropertyChanged
{
    public string Path { get; } = path;
    public string AnalyzeLabel => UiText.Format("AnalyzeFolderLabel", Path);
    public string RemoveLabel => UiText.Format("RemoveFolderLabel", Path);
    private string _status = UiText.Get("Pending");
    public string Status
    {
        get => _status;
        set
        {
            if (_status == value) return;
            _status = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
        }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
}

