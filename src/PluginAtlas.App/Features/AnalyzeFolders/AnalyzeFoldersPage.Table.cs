// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using PluginAtlas.Localization;

namespace PluginAtlas.Features.AnalyzeFolders;

public sealed partial class AnalyzeFoldersPage
{
    private static readonly (string Key, Symbol Icon, Func<PluginProductRow, string> Value)[] TableColumns =
    [
        ("Name", Symbol.Tag, row => row.Name),
        ("Format", Symbol.Document, row => row.Format),
        ("Vendor", Symbol.Contact, row => row.Vendor),
        ("Version", Symbol.Calendar, row => row.Version),
        ("Type", Symbol.Audio, row => row.Kind),
        ("ScanFolders", Symbol.Folder, row => row.SourceFolders),
        ("FilePath", Symbol.Link, row => row.ModulePath),
        ("Status", Symbol.Flag, row => row.Status)
    ];

    private readonly List<(Button Header, TextBlock Title, TextBlock Arrow, TextBox Filter)> _columnControls = [];
    private int _sortColumn;
    private bool _sortDescending;

    private void InitializeTableColumns()
    {
        for (var index = 0; index < TableColumns.Length; index++)
        {
            var column = index;
            var (key, symbol, _) = TableColumns[column];
            var header = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(6, 4, 6, 4)
            };
            var icon = new Viewbox
            {
                Width = 14,
                Height = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Child = new SymbolIcon(symbol)
            };
            var title = new TextBlock
            {
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            var arrow = new TextBlock { FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            var headerContent = new Grid { ColumnSpacing = 4 };
            headerContent.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerContent.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(title, 1);
            Grid.SetColumn(arrow, 2);
            headerContent.Children.Add(icon);
            headerContent.Children.Add(title);
            headerContent.Children.Add(arrow);
            header.Content = headerContent;
            header.Click += (_, _) => SortBy(column);
            AutomationProperties.SetAutomationId(header, "Sort" + key);

            var filter = new TextBox
            {
                MinWidth = 0,
                Padding = new Thickness(6, 4, 6, 4)
            };
            AutomationProperties.SetAutomationId(filter, "Filter" + key);
            filter.TextChanged += Filter_Changed;

            var controls = new StackPanel { Spacing = 4, Margin = new Thickness(0, 0, 6, 0) };
            controls.Children.Add(header);
            controls.Children.Add(filter);
            Grid.SetColumn(controls, column);
            ColumnHeaders.Children.Add(controls);
            _columnControls.Add((header, title, arrow, filter));
        }
        UpdateColumnTexts();
    }

    private void UpdateColumnTexts()
    {
        for (var index = 0; index < _columnControls.Count; index++)
        {
            var (header, title, _, filter) = _columnControls[index];
            title.Text = UiText.Get("Xaml." + TableColumns[index].Key);
            ToolTipService.SetToolTip(header, UiText.Format("SortColumn", title.Text));
            filter.PlaceholderText = UiText.Get("ColumnFilter");
            var filterLabel = UiText.Format("FilterColumn", title.Text);
            AutomationProperties.SetName(filter, filterLabel);
            ToolTipService.SetToolTip(filter, filterLabel);
        }
        UpdateSortHeaders();
    }

    private void SortBy(int column)
    {
        _sortDescending = _sortColumn == column && !_sortDescending;
        _sortColumn = column;
        UpdateSortHeaders();
        ApplyFilter();
    }

    private void UpdateSortHeaders()
    {
        for (var index = 0; index < _columnControls.Count; index++)
        {
            var (header, title, arrow, _) = _columnControls[index];
            var active = index == _sortColumn;
            arrow.Text = _sortDescending ? "↓" : "↑";
            arrow.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            var name = UiText.Format("SortColumn", title.Text);
            var direction = _sortDescending ? "SortDescending" : "SortAscending";
            AutomationProperties.SetName(header, active ? $"{name} ({UiText.Get(direction)})" : name);
        }
    }

    private IEnumerable<PluginProductRow> QueryRows()
    {
        var query = Search.Text.Trim();
        var format = FormatFilter.SelectedIndex > 0 ? FormatFilter.SelectedItem as string : null;
        var filters = _columnControls.Select((control, index) =>
                (Value: TableColumns[index].Value, Query: control.Filter.Text.Trim()))
            .Where(filter => filter.Query.Length > 0).ToArray();

        var matching = _rows.Where(row =>
            (format is null || row.Formats.Contains(format))
            && (query.Length == 0 || TableColumns.Any(column => Matches(column.Value(row), query)))
            && filters.All(filter => Matches(filter.Value(row), filter.Query)));
        var key = TableColumns[_sortColumn].Value;
        var comparer = UiText.Culture.CompareInfo.GetStringComparer(
            CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);
        return _sortDescending ? matching.OrderByDescending(key, comparer) : matching.OrderBy(key, comparer);
    }

    private static bool Matches(string value, string query) =>
        value.Contains(query, StringComparison.OrdinalIgnoreCase);
}
