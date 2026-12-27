// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.ComponentModel;

namespace PluginAtlas.Localization;

/// <summary>Provides the "Xaml." texts to bindings and refreshes them when the language changes.</summary>
public sealed partial class XamlText : INotifyPropertyChanged
{
    public XamlText() => UiText.LanguageChanged += () => PropertyChanged?.Invoke(this, new("Item[]"));

    public string this[string key] => UiText.Get("Xaml." + key);

    public event PropertyChangedEventHandler? PropertyChanged;
}
