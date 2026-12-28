// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using PluginAtlas.Features.Settings;
using System.Globalization;
using PluginAtlas.Localization;
using System.Diagnostics;
using PluginAtlas.Features.InspectPlugin;
using PluginAtlas.Features.ScanLibrary;
using PluginAtlas.Features.ShowWhatsNew;

foreach (var (culture, title, action) in new[]
{
    ("de-AT", "Deine Plugin-Bibliothek", "Alle analysieren"),
    ("en-GB", "Your plug-in library", "Analyze all"),
    ("fr-CA", "Votre bibliothèque de plug-ins", "Tout analyser"),
    ("es-MX", "Tu biblioteca de plugins", "Analizar todo"),
    ("it-IT", "Your plug-in library", "Analyze all")
})
{
    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
    if (UiText.Get("Xaml.LibraryTitle") != title || UiText.Get("Xaml.AnalyzeAll") != action)
        throw new Exception($"Unexpected localization for {culture}");
    Console.WriteLine($"PASS: localization for {culture}");
}
CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
var languageChanges = 0;
UiText.LanguageChanged += () => languageChanges++;
UiText.SetLanguage("fr");
UiText.SetLanguage("fr");
if (UiText.Get("Xaml.AnalyzeAll") != "Tout analyser" || languageChanges != 1)
    throw new Exception("The chosen language did not apply immediately");
UiText.SetLanguage(null);
if (UiText.Get("Xaml.AnalyzeAll") != "Alle analysieren" || languageChanges != 2)
    throw new Exception("The Windows language was not restored");
Console.WriteLine("PASS: a language change applies immediately");

// A text that is missing in a translation would silently appear in English.
var resources = new System.Resources.ResourceManager("PluginAtlas.Localization.Strings", typeof(UiText).Assembly);
HashSet<string> TextKeys(CultureInfo culture) =>
    [.. resources.GetResourceSet(culture, true, false)!.Cast<System.Collections.DictionaryEntry>().Select(entry => (string)entry.Key)];
var textKeys = TextKeys(CultureInfo.InvariantCulture);
foreach (var language in new[] { "de", "es", "fr" })
    if (!textKeys.SetEquals(TextKeys(CultureInfo.GetCultureInfo(language))))
        throw new Exception($"The texts for {language} are not complete");
Console.WriteLine("PASS: all texts are translated");

var settingsPath = Path.Combine(Path.GetTempPath(), $"PluginAtlas-check-{Guid.NewGuid():N}.json");
var settings = new PreferencesStore(settingsPath);
try
{
    if (settings.Load() != new Preferences()) throw new Exception("Invalid default settings");
    settings.Save(new Preferences("es", Appearance.Dark));
    if (new PreferencesStore(settingsPath).Load() != new Preferences("es", Appearance.Dark))
        throw new Exception("Language and appearance did not survive reloading");
    File.WriteAllText(settingsPath, """{"Language":"unknown","Appearance":99}""");
    if (settings.Load() != new Preferences()) throw new Exception("Invalid settings were not normalized");
    var folder = Path.GetTempPath();
    settings.Save(new Preferences("es", Appearance.Dark, new[] { folder }));
    var restored = new PreferencesStore(settingsPath).Load();
    if (restored.Language != "es" || restored.Appearance != Appearance.Dark ||
        restored.ScanFolders is not { Length: 1 } || restored.ScanFolders[0] != folder)
        throw new Exception("Folder settings did not survive reloading");
    settings.Save(restored with { ScanFolders = [] });
    if (settings.Load().ScanFolders is not { Length: 0 })
        throw new Exception("Explicitly empty folder settings must survive reloading");
    Console.WriteLine("PASS: settings defaults, persistence and recovery");
}
finally { File.Delete(settingsPath); }

var drives = Directory.CreateTempSubdirectory("PluginAtlasDrives");
try
{
    var first = Path.Combine(drives.FullName, "First");
    var second = Path.Combine(drives.FullName, "Second");
    var vst3 = Directory.CreateDirectory(Path.Combine(first, "Program Files", "Common Files", "VST3")).FullName;
    var aax = Directory.CreateDirectory(Path.Combine(second, "Program Files", "Common Files", "Avid", "Audio", "Plug-Ins")).FullName;
    Directory.CreateDirectory(Path.Combine(second, "Program Files (x86)", "Common Files", "VST3"));
    if (!PreferencesStore.StandardFolders([first, second, Path.Combine(drives.FullName, "Missing")]).SequenceEqual([vst3, aax]))
        throw new Exception("Standard folders on other drives were not found");
    var defaults = PreferencesStore.DefaultScanFolders();
    if (defaults.Distinct(StringComparer.OrdinalIgnoreCase).Count() != defaults.Length || !defaults.All(Directory.Exists))
        throw new Exception("Default folders must exist and be unique");
    Console.WriteLine("PASS: standard folders on every drive");
}
finally { drives.Delete(recursive: true); }

var updates = Directory.CreateTempSubdirectory("PluginAtlasUpdates");
try
{
    const string changelog = "# Changelog\r\n\r\nIntro\r\n\r\n## 1.10.0\r\n\r\n- **Ten:** text\r\n\r\n## 1.9.0\r\n\r\nNine\r\n\r\n## 1.8.0\r\n\r\nEight\r\n";
    void Expect(string folder, string current, string expected, string name)
    {
        var notes = new ShowWhatsNewHandler(folder, changelog).Handle(Version.Parse(current));
        if (string.Join(";", notes.Select(release => release.Version)) != expected) throw new Exception("FAIL: " + name);
        Console.WriteLine("PASS: " + name);
    }
    var fresh = Path.Combine(updates.FullName, "New");
    Expect(fresh, "1.8.0", "", "no release notes after a new installation");
    Expect(fresh, "1.10.0", "1.10.0;1.9.0", "release notes of all skipped versions after an update");
    Expect(fresh, "1.10.0", "", "release notes appear only once");
    Expect(fresh, "1.9.0", "", "no release notes for an older version");
    Expect(fresh, "1.11.0", "1.10.0", "a version without an entry is skipped");
    var existing = Directory.CreateDirectory(Path.Combine(updates.FullName, "Existing")).FullName;
    Expect(existing, "1.10.0", "1.10.0", "current release notes after an update from a version without a marker");
    if (!ShowWhatsNewHandler.Parse(changelog)[0].Lines.SequenceEqual(["- **Ten:** text"]))
        throw new Exception("Unexpected release notes");
    using var reader = new StreamReader(typeof(ShowWhatsNewHandler).Assembly.GetManifestResourceStream("CHANGELOG.md")!);
    if (ShowWhatsNewHandler.Parse(reader.ReadToEnd()) is not { Count: > 0 } releases || releases.Any(release => release.Lines.Count == 0))
        throw new Exception("CHANGELOG.md has a version without text");
    Console.WriteLine("PASS: CHANGELOG.md is readable");
}
finally { updates.Delete(recursive: true); }

if (args.Length != 1) throw new ArgumentException("Supply the native Release build directory.");
var native = Path.GetFullPath(args[0]);
var fixture = Path.Combine(native, "MetadataFixture.vst3");
var hang = Path.Combine(native, "HangFixture.vst3");
var crash = Path.Combine(native, "CrashFixture.vst3");
var root = Path.Combine(Path.GetTempPath(), "PluginAtlasChecks", Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
// A unique process name keeps scanners of a running app or another test run out of the leftover checks.
var scanner = Path.Combine(root, $"PluginAtlas.Checks.{Guid.NewGuid():N}.exe");
try
{
    File.Copy(Path.Combine(native, "PluginAtlas.Scanner.Native.exe"), scanner);
    void Check(bool success, string name)
    {
        if (!success) throw new Exception("FAIL: " + name);
        Console.WriteLine("PASS: " + name);
    }
    var bundle = Path.Combine(root, "Test ä 插件.vst3");
    var binaryFolder = Path.Combine(bundle, "Contents", "x86_64-win");
    Directory.CreateDirectory(binaryFolder);
    File.Copy(fixture, Path.Combine(binaryFolder, Path.GetFileName(bundle)));
    File.WriteAllText(Path.Combine(binaryFolder, "Nested.vst3"), "not a plugin");
    var invalid = Path.Combine(root, "Invalid.VST3");
    File.WriteAllText(invalid, "not a plugin");
    Directory.CreateDirectory(Path.Combine(root, "Synth.aaxplugin"));
    File.WriteAllText(Path.Combine(root, "unrelated.dll"), "not a plugin");
    var inventory = new ScanLibraryHandler().Handle(new(root));
    Check(inventory.Modules.Count == 3 && inventory.Modules.Count(m => m.Format == "VST3") == 2,
        "bundle boundaries, upper-case extension, AAX discovery and DLL exclusion");
    try { new ScanLibraryHandler().Handle(new(Path.Combine(root, "missing"))); throw new Exception("Missing directory accepted"); }
    catch (DirectoryNotFoundException) { Console.WriteLine("PASS: missing scan directory"); }
    await ShelveAaxPluginsChecks.RunAsync();
    await MultiFolderChecks.RunAsync(scanner, fixture, crash, hang);
    var inspector = new InspectPluginHandler(scanner);
    var result = await inspector.HandleAsync(new(fixture));
    Check(result.Error is null && result.Plugins.Count == 2, "real SDK factory inspection, multiple classes, controllers excluded");
    Check(result.Plugins.Any(p => p.Name == "Test \"EQ\"" && p.Version == "1.2.3" && p.Vendor == "Plugin Atlas Test" && p.Kind == "Effekt"),
        "JSON escaping, vendor, version and effect classification");
    Check(result.Plugins.Any(p => p.Name == "Test Synth Ä" && p.Kind == "Instrument" && p.ClassId.Length == 32),
        "Unicode metadata, instrument category and class ID");
    var unicode = await inspector.HandleAsync(new(bundle));
    Check(unicode.Error is null && unicode.Plugins.Count == 2, "Unicode bundle path including non-ANSI characters");
    Check((await inspector.HandleAsync(new(invalid))).Error is not null, "invalid VST3 produces an error");
    Check((await inspector.HandleAsync(new(crash))).Error is not null, "abrupt child exit does not crash the caller");
    var elapsed = Stopwatch.StartNew();
    var timedOut = await new InspectPluginHandler(scanner, TimeSpan.FromSeconds(1)).HandleAsync(new(hang));
    Check(timedOut.Error?.Contains("Zeitlimit") == true && elapsed.Elapsed < TimeSpan.FromSeconds(6), "hung factory times out");
    using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
    try { await inspector.HandleAsync(new(hang), cancellation.Token); throw new Exception("Cancellation ignored"); }
    catch (OperationCanceledException) { Console.WriteLine("PASS: caller cancellation"); }
    Check(MultiFolderChecks.StopLeftovers(scanner) == 0, "no child scanner left after timeout/cancellation");
    Check((await new InspectPluginHandler(Path.Combine(root, "missing.exe")).HandleAsync(new(fixture))).Error is not null, "missing scanner reported");
    Check((await inspector.HandleAsync(new(Path.Combine(root, "Synth.aaxplugin")))).Error is not null, "unsupported format reported");
}
finally
{
    // Only this test's newly-created, uniquely named fixture folder is removed.
    var expectedParent = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "PluginAtlasChecks"));
    if (Path.GetDirectoryName(Path.GetFullPath(root)) != expectedParent) throw new Exception("Unexpected fixture directory");
    Directory.Delete(root, recursive: true);
}

