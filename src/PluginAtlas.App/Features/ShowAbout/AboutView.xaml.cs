// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PluginAtlas.Features.UpdateApp;
using PluginAtlas.Localization;

namespace PluginAtlas.Features.ShowAbout;

/// <summary>Shows the version, copyright and licenses of the app.</summary>
public sealed partial class AboutView : UserControl
{
    private bool _licenseOpen;

    public AboutView()
    {
        InitializeComponent();
        ShowVersion();
        UiText.LanguageChanged += ShowVersion;
    }

    // Builds started from the source folder have no version of their own.
    private void ShowVersion() => VersionText.Text = AppUpdate.InstalledVersion is { } version
        ? UiText.Format("AppVersion", version)
        : UiText.Get("DevelopmentVersion");

    private async void License_Click(object sender, RoutedEventArgs e)
    {
        if (_licenseOpen || sender is not HyperlinkButton { Tag: string fileName } button) return;
        _licenseOpen = true;
        try
        {
            using var reader = new StreamReader(typeof(AboutView).Assembly.GetManifestResourceStream(fileName)!);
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
}
