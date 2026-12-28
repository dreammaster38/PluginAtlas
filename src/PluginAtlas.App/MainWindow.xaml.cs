// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PluginAtlas.Features.Settings;
using PluginAtlas.Features.AnalyzeFolders;
using PluginAtlas.Features.ShowWhatsNew;
using PluginAtlas.Features.UpdateApp;
using PluginAtlas.Localization;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace PluginAtlas;

/// <summary>
/// The application window. This hosts a Frame that displays pages. Add your
/// UI and logic to Features/AnalyzeFolders/AnalyzeFoldersPage.xaml instead of here so you
/// can use Page features such as navigation events and the Loaded lifecycle.
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly AppUpdate _update = new();
    private string? _updateVersion;

    internal MainWindow(PreferencesStore settings, Preferences preferences)
    {
        InitializeComponent();
        // Comes first, because the features below may create the data folder that tells an update from a new installation.
        ShowWhatsNewAfterUpdate();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "PluginAtlas.ico"));

        SettingsPanel.Initialize(settings, preferences, this);
        ShellRoot.ActualThemeChanged += (_, _) => UpdateCaptionColors();
        SettingsPanel.AppearanceChanged += ApplyAppearance;
        ApplyAppearance(preferences.Appearance);
        Navigation.SelectedItem = LibraryItem;

        // Navigate the root frame to the main page on startup.
        RootFrame.Navigate(typeof(AnalyzeFoldersPage));
        var library = (AnalyzeFoldersPage)RootFrame.Content;
        library.UpdateScanFolders(SettingsPanel.ScanFolders);
        SettingsPanel.ScanFoldersChanged += library.UpdateScanFolders;
        var display = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Primary);
        AppWindow.Resize(new Windows.Graphics.SizeInt32(Math.Min(1600, display.WorkArea.Width - 48), Math.Min(1100, display.WorkArea.Height - 48)));
        UiText.LanguageChanged += ShowUpdateMessage;
        _ = OfferUpdateAsync();
    }

    private void ShowWhatsNewAfterUpdate()
    {
        if (AppUpdate.InstalledVersion is not { } version) return;
        var releases = ShowWhatsNewHandler.ForCurrentUser().Handle(version);
        if (releases.Count == 0) return;
        // A dialog needs the XamlRoot, which exists only once the content is loaded.
        ShellRoot.Loaded += async (_, _) => await WhatsNewDialog.ShowAsync(ShellRoot, releases);
    }

    private async Task OfferUpdateAsync()
    {
        if (await _update.DownloadAsync() is not { } version) return;
        _updateVersion = version;
        ShowUpdateMessage();
        UpdateBar.IsOpen = true;
    }

    private void ShowUpdateMessage()
    {
        if (_updateVersion is not null) UpdateBar.Message = UiText.Format("UpdateReady", _updateVersion);
    }

    private void UpdateRestart_Click(object sender, RoutedEventArgs e)
    {
        _update.InstallAfterExit();
        Close();
    }

    private void Navigation_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        SettingsPanel.Visibility = VisibleFor(SettingsItem);
        AboutPanel.Visibility = VisibleFor(AboutItem);
        RootFrame.Visibility = VisibleFor(LibraryItem);

        Visibility VisibleFor(NavigationViewItem item) =>
            ReferenceEquals(args.SelectedItem, item) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyAppearance(Appearance appearance)
    {
        ShellRoot.RequestedTheme = appearance switch
        {
            Appearance.Light => ElementTheme.Light,
            Appearance.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default
        };
        UpdateCaptionColors();
    }

    private void UpdateCaptionColors()
    {
        var titleBar = AppWindow.TitleBar;
        // Leave system caption colors in place for Windows and contrast themes.
        var useSystem = ShellRoot.RequestedTheme == ElementTheme.Default ||
            new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast;
        Windows.UI.Color? foreground = useSystem ? null :
            ShellRoot.ActualTheme == ElementTheme.Dark ? Microsoft.UI.Colors.White : Microsoft.UI.Colors.Black;
        titleBar.ButtonForegroundColor = foreground;
        titleBar.ButtonHoverForegroundColor = foreground;
        titleBar.ButtonPressedForegroundColor = foreground;
    }
}


