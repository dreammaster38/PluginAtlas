// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Text.Json;

using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.Storage.Pickers;
using PluginAtlas.Localization;
using Windows.ApplicationModel.DataTransfer;

namespace PluginAtlas.Features.AnalyzeFolders;

public sealed partial class AnalyzeFoldersPage
{
    private bool _exporting;

    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        if (_exporting) return;
        var rows = VisibleRows.SelectMany(product => product.Installations).ToArray();
        _exporting = true; // A disabled button would lose the focus.
        try
        {
            var picker = new FileSavePicker(XamlRoot.ContentIslandEnvironment.AppWindowId)
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = $"Plugin Atlas {DateTime.Now:yyyy-MM-dd}",
                DefaultFileExtension = ".xlsx"
            };
            picker.FileTypeChoices.Add("Excel", [".xlsx"]);
            if (await picker.PickSaveFileAsync() is not { } file) return;
            await Task.Run(() =>
            {
                using var workbook = new MemoryStream();
                ExcelExport.Write(workbook, rows);
                File.WriteAllBytes(file.Path, workbook.ToArray());
            });
            ShowStatus(() => UiText.Format("ExportDone", rows.Length, file.Path));
        }
        catch (Exception ex) { ShowStatus(() => UiText.Format("ExportFailed", ex.Message)); }
        finally { _exporting = false; }
    }

    private StackPanel PathActions(string path)
    {
        var show = new Button { Content = UiText.Get("ShowInExplorer") };
        show.Click += (_, _) => ShowInExplorer(path);
        var copy = new Button { Content = new SymbolIcon(Symbol.Copy) };
        AutomationProperties.SetName(copy, UiText.Get("CopyPath"));
        ToolTipService.SetToolTip(copy, UiText.Get("CopyPath"));
        copy.Click += (_, _) => CopyPath(path);
        return new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { show, copy } };
    }

    private void ShowInExplorer(string path)
    {
        if (!Path.Exists(path))
        {
            ShowStatus(() => UiText.Format("PathMissing", path));
            return;
        }
        try { Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\""))?.Dispose(); }
        catch (System.ComponentModel.Win32Exception ex) { ShowStatus(() => ex.Message); }
    }

    private void CopyPath(string path)
    {
        try
        {
            var content = new DataPackage();
            content.SetText(path);
            Clipboard.SetContent(content);
            Clipboard.Flush(); // Keep the path available after the app closes.
            ShowStatus(() => UiText.Get("PathCopied"));
        }
        catch (System.Runtime.InteropServices.COMException ex) { ShowStatus(() => ex.Message); }
    }
}
