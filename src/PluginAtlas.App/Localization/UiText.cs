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

    private static CultureInfo? _language;

    /// <summary>The chosen language, or the Windows language if none is chosen.</summary>
    // Kept here instead of in CultureInfo.CurrentUICulture, because a running analysis would keep the culture it started with.
    public static CultureInfo Culture => _language ?? CultureInfo.CurrentUICulture;

    public static event Action? LanguageChanged;

    public static void SetLanguage(string? language)
    {
        var culture = language is null ? null : CultureInfo.GetCultureInfo(language);
        if (Equals(culture, _language)) return;
        _language = culture;
        LanguageChanged?.Invoke();
    }

    public static string Get(string key) =>
        Resources.GetString(key, Culture)
        ?? throw new InvalidOperationException($"Missing UI resource: {key}");

    public static string Format(string key, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);
}
