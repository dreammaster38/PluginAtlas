// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using PluginAtlas.Features.InspectPlugin;
using FileAccessMode = Windows.Storage.FileAccessMode;
using StorageFile = Windows.Storage.StorageFile;

namespace PluginAtlas.Features.AnalyzeFolders;

public sealed partial class AnalyzeFoldersPage
{
    private void UpdateProductPreview(PluginProductRow? product)
    {
        if (product is null)
        {
            ProductPreview.Child = null;
            ProductPreview.Visibility = Visibility.Collapsed;
            return;
        }

        var fallback = new SymbolIcon(product.Installations[0].Type switch
        {
            PluginType.Instrument => Symbol.Audio,
            PluginType.Effect => Symbol.Filter,
            _ => Symbol.Library
        });
        ProductPreview.Child = fallback;
        ProductPreview.Visibility = Visibility.Visible;

        if (product.Installations.Any(row => row.Format == "VST3" && row.ClassId.Length > 0))
            _ = LoadProductPreviewAsync(product, fallback);
    }

    private async Task LoadProductPreviewAsync(PluginProductRow product, SymbolIcon fallback)
    {
        var paths = await Task.Run(() => product.Installations
            .Where(row => row.Format == "VST3")
            .SelectMany(FindSnapshots).ToArray());
        foreach (var path in paths)
        {
            if (ProductPreview.Child != fallback) return;
            var bitmap = new BitmapImage { DecodePixelWidth = 640 };
            try
            {
                var file = await StorageFile.GetFileFromPathAsync(path);
                using var stream = await file.OpenAsync(FileAccessMode.Read);
                await bitmap.SetSourceAsync(stream);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or COMException or ArgumentException)
            {
                continue;
            }

            if (ProductPreview.Child != fallback) return;
            var image = new Image { Source = bitmap, Stretch = Stretch.Uniform };
            AutomationProperties.SetAutomationId(image, "ProductPreviewImage");
            AutomationProperties.SetName(image, product.Name);
            ProductPreview.Child = image;
            return;
        }
    }

    private static string[] FindSnapshots(PluginTableRow installation)
    {
        var classId = installation.ClassId;
        if (classId.Length != 32 || !classId.All(char.IsAsciiHexDigit)) return [];

        try
        {
            var directory = installation.ModulePath;
            foreach (var segment in new[] { "Contents", "Resources", "Snapshots" })
            {
                directory = Path.Combine(directory, segment);
                const FileAttributes directoryMask = FileAttributes.Directory | FileAttributes.ReparsePoint;
                if (!Directory.Exists(directory) ||
                    (File.GetAttributes(directory) & directoryMask) != FileAttributes.Directory)
                    return [];
            }

            var options = new EnumerationOptions
            {
                AttributesToSkip = FileAttributes.ReparsePoint,
                MatchCasing = MatchCasing.CaseInsensitive
            };
            var prefix = classId + "_snapshot";
            return Directory.EnumerateFiles(directory, prefix + "*.png", options)
                .Select(path => (Path: path, Scale: SnapshotScale(Path.GetFileNameWithoutExtension(path), prefix)))
                .Where(snapshot => snapshot.Scale > 0)
                .OrderByDescending(snapshot => snapshot.Scale)
                .Select(snapshot => snapshot.Path).ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static double SnapshotScale(string name, string prefix)
    {
        if (name.Equals(prefix, StringComparison.OrdinalIgnoreCase)) return 1;
        if (!name.StartsWith(prefix + "_", StringComparison.OrdinalIgnoreCase) || !name.EndsWith('x'))
            return 0;
        return double.TryParse(name.AsSpan(prefix.Length + 1, name.Length - prefix.Length - 2),
            NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var scale) && double.IsFinite(scale)
            ? scale : 0;
    }
}
