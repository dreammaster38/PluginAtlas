// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using System.Text.Json;

using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using PluginAtlas.Localization;

namespace PluginAtlas.Features.AnalyzeFolders;

// Writes a single-sheet .xlsx workbook. The format is a ZIP archive with a few XML parts.
internal static class ExcelExport
{
    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Relations = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PackageRelations = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const string PartTypes = "application/vnd.openxmlformats-officedocument.spreadsheetml.";
    private const int MaxCellLength = 32767;

    private static readonly (string Label, int Width, Func<PluginTableRow, object?> Value)[] Columns =
    [
        ("Xaml.Name", 34, row => row.Name),
        ("Xaml.Format", 10, row => row.Format),
        ("Xaml.Vendor", 26, row => row.Vendor),
        ("Xaml.Version", 16, row => row.Version),
        ("Xaml.Type", 14, row => row.Kind),
        ("SizeColumn", 14, row => row.SizeBytes / 1048576d),
        ("Xaml.FilePath", 70, row => row.ModulePath),
        ("Xaml.ScanFolders", 44, row => row.SourceFolders),
        ("Xaml.Status", 20, row => row.Status),
        ("ClassIdColumn", 36, row => row.ClassId)
    ];

    // One line for each plug-in in each installation, in the given order.
    public static void Write(Stream stream, IEnumerable<PluginTableRow> rows)
    {
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
        AddPart(archive, "[Content_Types].xml", $"""
            <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="{PartTypes}sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="{PartTypes}worksheet+xml"/><Override PartName="/xl/styles.xml" ContentType="{PartTypes}styles+xml"/></Types>
            """);
        AddPart(archive, "_rels/.rels", $"""
            <Relationships xmlns="{PackageRelations}"><Relationship Id="rId1" Type="{Relations}/officeDocument" Target="xl/workbook.xml"/></Relationships>
            """);
        AddPart(archive, "xl/workbook.xml", $"""
            <workbook xmlns="{Main}" xmlns:r="{Relations}"><sheets><sheet name="Plugins" sheetId="1" r:id="rId1"/></sheets></workbook>
            """);
        AddPart(archive, "xl/_rels/workbook.xml.rels", $"""
            <Relationships xmlns="{PackageRelations}"><Relationship Id="rId1" Type="{Relations}/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="{Relations}/styles" Target="styles.xml"/></Relationships>
            """);
        // Cell styles: 0 = text, 1 = bold header, 2 = number with two decimals.
        AddPart(archive, "xl/styles.xml", $"""
            <styleSheet xmlns="{Main}"><fonts count="2"><font><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="11"/><name val="Calibri"/></font></fonts><fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills><borders count="1"><border/></borders><cellStyleXfs count="1"><xf/></cellStyleXfs><cellXfs count="3"><xf xfId="0"/><xf xfId="0" fontId="1" applyFont="1"/><xf xfId="0" numFmtId="4" applyNumberFormat="1"/></cellXfs></styleSheet>
            """);
        using var part = archive.CreateEntry("xl/worksheets/sheet1.xml").Open();
        using var xml = XmlWriter.Create(part, new() { Encoding = new UTF8Encoding(false) });
        WriteSheet(xml, rows);
    }

    private static void WriteSheet(XmlWriter xml, IEnumerable<PluginTableRow> rows)
    {
        xml.WriteStartElement("worksheet", Main);
        xml.WriteRaw("""<sheetViews><sheetView workbookViewId="0"><pane ySplit="1" topLeftCell="A2" activePane="bottomLeft" state="frozen"/></sheetView></sheetViews>""");
        xml.WriteStartElement("cols", Main);
        for (var index = 0; index < Columns.Length; index++)
        {
            var number = (index + 1).ToString(CultureInfo.InvariantCulture);
            xml.WriteStartElement("col", Main);
            xml.WriteAttributeString("min", number);
            xml.WriteAttributeString("max", number);
            xml.WriteAttributeString("width", Columns[index].Width.ToString(CultureInfo.InvariantCulture));
            xml.WriteAttributeString("customWidth", "1");
            xml.WriteEndElement();
        }
        xml.WriteEndElement();
        xml.WriteStartElement("sheetData", Main);
        var last = 1;
        WriteRow(xml, last, Columns.Select(column => (object?)UiText.Get(column.Label)), textStyle: "1");
        foreach (var row in rows) WriteRow(xml, ++last, Columns.Select(column => column.Value(row)), textStyle: "0");
        xml.WriteEndElement();
        xml.WriteStartElement("autoFilter", Main);
        xml.WriteAttributeString("ref", $"A1:{ColumnName(Columns.Length - 1)}{last}");
        xml.WriteEndElement();
        xml.WriteEndElement();
    }

    private static void WriteRow(XmlWriter xml, int number, IEnumerable<object?> values, string textStyle)
    {
        xml.WriteStartElement("row", Main);
        xml.WriteAttributeString("r", number.ToString(CultureInfo.InvariantCulture));
        var column = -1;
        foreach (var value in values)
        {
            column++;
            if (value is null or "" or "—") continue;
            xml.WriteStartElement("c", Main);
            xml.WriteAttributeString("r", $"{ColumnName(column)}{number}");
            if (value is double size)
            {
                xml.WriteAttributeString("s", "2");
                xml.WriteElementString("v", Main, size.ToString("R", CultureInfo.InvariantCulture));
            }
            else
            {
                // Inline strings are always text, so a name that starts with "=" cannot become a formula.
                xml.WriteAttributeString("s", textStyle);
                xml.WriteAttributeString("t", "inlineStr");
                xml.WriteStartElement("is", Main);
                xml.WriteStartElement("t", Main);
                xml.WriteAttributeString("xml", "space", null, "preserve");
                xml.WriteString(Clean((string)value));
                xml.WriteEndElement();
                xml.WriteEndElement();
            }
            xml.WriteEndElement();
        }
        xml.WriteEndElement();
    }

    // Plug-in metadata may contain characters that XML does not allow.
    private static string Clean(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            if (rune.Value <= char.MaxValue && !XmlConvert.IsXmlChar((char)rune.Value)) continue;
            if (result.Length + rune.Utf16SequenceLength > MaxCellLength) break;
            result.Append(rune.ToString());
        }
        return result.ToString();
    }

    private static char ColumnName(int index) => (char)('A' + index);

    private static void AddPart(ZipArchive archive, string name, string content)
    {
        using var writer = new StreamWriter(archive.CreateEntry(name).Open(), new UTF8Encoding(false));
        writer.Write("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""" + content);
    }
}
