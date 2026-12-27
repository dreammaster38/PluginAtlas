// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using PluginAtlas.Localization;
using System.ComponentModel;

namespace PluginAtlas.Features.AnalyzeFolders;

public sealed class FolderEntry(string path) : INotifyPropertyChanged
{
    public string Path { get; } = path;
    public string AnalyzeLabel => UiText.Format("AnalyzeFolderLabel", Path);
    public string RemoveLabel => UiText.Format("RemoveFolderLabel", Path);
    public override string ToString() => Path; // Screen readers read this as the name of the entry.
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

