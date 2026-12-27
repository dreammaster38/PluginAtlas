// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using PluginAtlas.Features.AnalyzeFolders;
using PluginAtlas.Localization;
using Windows.Storage.Pickers;

namespace PluginAtlas.Features.Settings;

public sealed partial class SettingsView : UserControl
{
    private PreferencesStore? _store;
    private Preferences _current = new();
    private readonly ObservableCollection<string> _scanFolders = [];
    private Window? _hostWindow;
    private bool _updating;
    private bool _licenseOpen;
    private bool _findingFolders;
    internal IReadOnlyList<string> ScanFolders => _scanFolders;
    internal event Action<Appearance>? AppearanceChanged;
    internal event Action<IReadOnlyList<string>>? ScanFoldersChanged;

    public SettingsView()
    {
        InitializeComponent();
        // A TextBlock does not report a new text to screen readers by itself.
        foreach (var message in new[] { SettingsMessage, FolderMessage })
            message.RegisterPropertyChangedCallback(TextBlock.TextProperty, (_, _) =>
            {
                if (message.Text.Length > 0)
                    FrameworkElementAutomationPeer.CreatePeerForElement(message)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
            });
    }

    internal void Initialize(PreferencesStore store, Preferences preferences, Window hostWindow)
    {
        _current = preferences;
        _hostWindow = hostWindow;
        foreach (var path in (preferences.ScanFolders ?? PreferencesStore.DefaultScanFolders())
                     .Where(path => !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path))
                     .Select(Path.TrimEndingDirectorySeparator)
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            _scanFolders.Add(path);
        }
        ConfiguredFolders.ItemsSource = _scanFolders;
        SetChoices();
        _store = store;
    }

    private void SetChoices()
    {
        _updating = true;
        // A closed ComboBox shows a new text only after a new selection.
        LanguageChoice.SelectedIndex = AppearanceChoice.SelectedIndex = -1;
        LanguageChoice.SelectedIndex = PreferencesStore.Languages.ToList().IndexOf(_current.Language);
        AppearanceChoice.SelectedIndex = (int)_current.Appearance;
        _updating = false;
    }

    private void Choice_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_updating || _store is null || LanguageChoice.SelectedIndex < 0 || AppearanceChoice.SelectedIndex < 0)
            return;

        var previousLanguage = _current.Language;
        var choice = _current with
        {
            Language = PreferencesStore.Languages[LanguageChoice.SelectedIndex],
            Appearance = (Appearance)AppearanceChoice.SelectedIndex
        };
        if (!TrySave(choice, SettingsMessage))
        {
            SetChoices();
            return;
        }
        AppearanceChanged?.Invoke(choice.Appearance);
        SettingsMessage.Text = "";
        if (choice.Language == previousLanguage) return;
        FolderMessage.Text = "";
        UiText.SetLanguage(choice.Language);
        // The selection cannot be changed again until this event has ended.
        DispatcherQueue.TryEnqueue(SetChoices);
    }

    private void AddFolder_Click(object sender, RoutedEventArgs e) => AddFolder(FolderPath.Text);

    private void AddFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            FolderMessage.Text = UiText.Get("EnterFolder");
            return;
        }

        string normalized;
        try { normalized = AnalyzeFoldersHandler.NormalizeRoot(path); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException)
        {
            FolderMessage.Text = UiText.Format("InvalidFolder", ex.Message);
            return;
        }

        if (_scanFolders.Contains(normalized, StringComparer.OrdinalIgnoreCase))
        {
            FolderMessage.Text = UiText.Get("DuplicateFolder");
            return;
        }
        if (!TrySave(_current with { ScanFolders = [.. _scanFolders, normalized] }, FolderMessage)) return;
        _scanFolders.Add(normalized);
        ScanFoldersChanged?.Invoke(_scanFolders);
        FolderPath.Text = "";
        FolderMessage.Text = UiText.Get("FolderAdded");
    }

    private async void FindFolders_Click(object sender, RoutedEventArgs e)
    {
        if (_findingFolders) return;
        _findingFolders = true; // A disabled button would lose the focus.
        try
        {
            // Drives that are asleep can take a moment to answer.
            var found = await Task.Run(PreferencesStore.DefaultScanFolders);
            var added = found.Except(_scanFolders, StringComparer.OrdinalIgnoreCase).ToArray();
            if (added.Length == 0)
            {
                FolderMessage.Text = UiText.Get("NoFoldersFound");
                return;
            }
            if (!TrySave(_current with { ScanFolders = [.. _scanFolders, .. added] }, FolderMessage)) return;
            foreach (var path in added) _scanFolders.Add(path);
            ScanFoldersChanged?.Invoke(_scanFolders);
            FolderMessage.Text = UiText.Format("FoldersFound", string.Join("\n", added));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            FolderMessage.Text = UiText.Format("BrowseFailed", ex.Message);
        }
        finally { _findingFolders = false; }
    }

    private async void Browse_Click(object sender, RoutedEventArgs e)
    {
        if (_hostWindow is null) return;
        try
        {
            var picker = new FolderPicker();
            picker.FileTypeFilter.Add("*");
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(_hostWindow));
            var folder = await picker.PickSingleFolderAsync();
            if (folder is not null) AddFolder(folder.Path);
        }
        catch (Exception ex) { FolderMessage.Text = UiText.Format("BrowseFailed", ex.Message); }
    }

    private void RemoveFolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: string path }) return;
        var remaining = _scanFolders.Where(folder => !string.Equals(folder, path, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (!TrySave(_current with { ScanFolders = remaining }, FolderMessage)) return;
        var index = _scanFolders.IndexOf(path);
        _scanFolders.Remove(path);
        ScanFoldersChanged?.Invoke(_scanFolders);
        FolderMessage.Text = UiText.Get("FolderRemoved");
        FocusRemoveButton(Math.Min(index, _scanFolders.Count - 1));
    }

    // The button that was used disappears with its folder, so the focus moves to the next one.
    private void FocusRemoveButton(int index)
    {
        ConfiguredFolders.UpdateLayout();
        var next = index < 0 ? null : FocusManager.FindFirstFocusableElement(ConfiguredFolders.ContainerFromIndex(index)) as Control;
        (next ?? FolderPath).Focus(FocusState.Programmatic);
    }

    private async void License_Click(object sender, RoutedEventArgs e)
    {
        if (_licenseOpen || sender is not HyperlinkButton { Tag: string fileName } button) return;
        _licenseOpen = true;
        try
        {
            using var reader = new StreamReader(typeof(SettingsView).Assembly.GetManifestResourceStream(fileName)!);
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                RequestedTheme = ActualTheme,
                Title = button.Content,
                Content = new ScrollViewer
                {
                    Content = new TextBlock { Text = await reader.ReadToEndAsync(), TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true }
                },
                CloseButtonText = UiText.Get("Close"),
                DefaultButton = ContentDialogButton.Close
            };
            dialog.Resources["ContentDialogMaxWidth"] = 720d;
            await dialog.ShowAsync();
        }
        finally { _licenseOpen = false; }
    }

    private bool TrySave(Preferences choice, TextBlock message)
    {
        if (_store is null) return false;
        try
        {
            _store.Save(choice);
            _current = choice;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            message.Text = UiText.Format("SettingsSaveFailed", ex.Message);
            return false;
        }
    }
}
