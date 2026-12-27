// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Globalization;
using System.Resources;

namespace PluginAtlas.Localization;

internal static class UiText
{
    private static readonly ResourceManager Resources = new("PluginAtlas.Localization.Strings", typeof(UiText).Assembly);

    public static string Get(string key) =>
        Resources.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new InvalidOperationException($"Missing UI resource: {key}");

    public static string Format(string key, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);

    public static IEnumerable<KeyValuePair<string, string>> GetXamlStrings()
    {
        var defaults = Resources.GetResourceSet(CultureInfo.InvariantCulture, true, false)!;
        foreach (System.Collections.DictionaryEntry entry in defaults)
        {
            if (entry.Key is string key && key.StartsWith("Xaml.", StringComparison.Ordinal))
                yield return new(key, Get(key));
        }
    }
}
