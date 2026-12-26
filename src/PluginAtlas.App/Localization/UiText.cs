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
