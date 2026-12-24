using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace SmartInventory.Domain.Helpers;

public static class ReportExportHelper
{
    public static byte[] BuildCsvBytes(string[] headers, IEnumerable<string[]> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", headers.Select(EscapeCell)));
        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",", row.Select(EscapeCell)));
        }
        // UTF-8 with BOM so Microsoft Excel opens Unicode/Myanmar text cleanly
        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        var result = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);
        return result;
    }

    /// <summary>
    /// Generates a native OpenXML Excel (.xlsx) workbook with bold styled headers
    /// and auto-sized column widths (no external NuGet packages required).
    /// </summary>
    public static byte[] BuildXlsxBytes(string sheetName, string[] headers, IEnumerable<string[]> rows, double[]? columnWidths = null)
    {
        var rowList = rows.ToList();
        var safeSheetName = string.IsNullOrWhiteSpace(sheetName) ? "Report" : sheetName.Trim();
        if (safeSheetName.Length > 31) safeSheetName = safeSheetName[..31];

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddEntry(zip, "[Content_Types].xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                  <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
                </Types>
                """);

            AddEntry(zip, "_rels/.rels",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);

            AddEntry(zip, "xl/_rels/workbook.xml.rels",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
                </Relationships>
                """);

            AddEntry(zip, "xl/workbook.xml",
                $"""
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                  <sheets>
                    <sheet name="{EscapeXml(safeSheetName)}" sheetId="1" r:id="rId1"/>
                  </sheets>
                </workbook>
                """);

            AddEntry(zip, "xl/styles.xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                  <fonts count="2">
                    <font><sz val="11"/><name val="Calibri"/></font>
                    <font><b/><sz val="11"/><color rgb="FFFFFFFF"/><name val="Calibri"/></font>
                  </fonts>
                  <fills count="3">
                    <fill><patternFill patternType="none"/></fill>
                    <fill><patternFill patternType="gray125"/></fill>
                    <fill><patternFill patternType="solid"><fgColor rgb="FF1E293B"/><bgColor indexed="64"/></patternFill></fill>
                  </fills>
                  <borders count="1">
                    <border><left/><right/><top/><bottom/><diagonal/></border>
                  </borders>
                  <cellStyleXfs count="1">
                    <xf numFmtId="0" fontId="0" fillId="0" borderId="0"/>
                  </cellStyleXfs>
                  <cellXfs count="2">
                    <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
                    <xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1"/>
                  </cellXfs>
                </styleSheet>
                """);

            // Build worksheet XML
            var ws = new StringBuilder();
            ws.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""");
            ws.Append("""<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">""");

            // Column widths (prevents Excel #### truncation!)
            ws.Append("<cols>");
            for (int c = 0; c < headers.Length; c++)
            {
                double w;
                if (columnWidths != null && c < columnWidths.Length)
                {
                    w = columnWidths[c];
                }
                else
                {
                    var maxLen = headers[c]?.Length ?? 8;
                    foreach (var r in rowList)
                    {
                        if (c < r.Length && (r[c]?.Length ?? 0) > maxLen)
                            maxLen = r[c].Length;
                    }
                    w = Math.Clamp(maxLen + 4, 12, 42);
                }
                ws.Append($"""<col min="{c + 1}" max="{c + 1}" width="{w.ToString("0.##", CultureInfo.InvariantCulture)}" customWidth="1"/>""");
            }
            ws.Append("</cols>");

            ws.Append("<sheetData>");

            // Header row (style index 1 = bold white on dark navy)
            ws.Append("""<row r="1">""");
            for (int c = 0; c < headers.Length; c++)
            {
                var cellRef = $"{ColLetter(c)}1";
                ws.Append($"""<c r="{cellRef}" t="inlineStr" s="1"><is><t>{EscapeXml(headers[c])}</t></is></c>""");
            }
            ws.Append("</row>");

            // Data rows
            for (int rIdx = 0; rIdx < rowList.Count; rIdx++)
            {
                int excelRow = rIdx + 2;
                var row = rowList[rIdx];
                ws.Append($"""<row r="{excelRow}">""");
                for (int c = 0; c < row.Length; c++)
                {
                    var cellRef = $"{ColLetter(c)}{excelRow}";
                    var val = row[c] ?? "";
                    ws.Append($"""<c r="{cellRef}" t="inlineStr"><is><t>{EscapeXml(val)}</t></is></c>""");
                }
                ws.Append("</row>");
            }

            ws.Append("</sheetData></worksheet>");
            AddEntry(zip, "xl/worksheets/sheet1.xml", ws.ToString());
        }

        return ms.ToArray();
    }

    private static void AddEntry(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Fastest);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string ColLetter(int index)
    {
        var sb = new StringBuilder();
        index++;
        while (index > 0)
        {
            index--;
            sb.Insert(0, (char)('A' + (index % 26)));
            index /= 26;
        }
        return sb.ToString();
    }

    private static string EscapeXml(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return SecurityElement.Escape(value) ?? "";
    }

    private static string EscapeCell(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }
}
