using System.IO.Compression;
using System.Security;
using System.Text;

namespace LinkUnifier;

public sealed class DocxReportExporter : IReportExporter
{
    public string FormatFolder => "docx";
    public string Extension => ".docx";

    public string Export(CategoryReportDocument doc, string reportsRootDir)
    {
        string dir = Path.Combine(reportsRootDir, FormatFolder);
        Directory.CreateDirectory(dir);
        string outPath = Path.Combine(dir, doc.FileSlug + Extension);

        using var fs = new FileStream(outPath, FileMode.Create, FileAccess.Write);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create);

        WriteEntry(zip, "[Content_Types].xml",
            """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://openxmlformats.org"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/></Types>""");

        WriteEntry(zip, "_rels/.rels",
            """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://openxmlformats.org"><Relationship Id="rId1" Type="http://openxmlformats.org" Target="word/document.xml"/></Relationships>""");

        WriteEntry(zip, "word/document.xml", BuildDocumentXml(doc));
        return outPath;
    }

    private static string BuildDocumentXml(CategoryReportDocument doc)
    {
        var sb = new StringBuilder();
        sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><w:document xmlns:w="http://openxmlformats.org"><w:body>""");
        sb.Append(Paragraph(doc.Title, bold: true, sizeHalfPts: 28));
        if (!string.IsNullOrWhiteSpace(doc.Subtitle))
            sb.Append(Paragraph(doc.Subtitle, bold: false, sizeHalfPts: 20));

        if (doc.Rows.Count == 0)
        {
            sb.Append(Paragraph(string.IsNullOrWhiteSpace(doc.FooterNote) ? "Няма записи." : doc.FooterNote, bold: false, sizeHalfPts: 20));
        }
        else if (doc.Headers.Count > 0)
        {
            sb.Append("""<w:tbl><w:tblPr><w:tblBorders><w:top w:val="single" w:sz="4"/><w:left w:val="single" w:sz="4"/><w:bottom w:val="single" w:sz="4"/><w:right w:val="single" w:sz="4"/><w:insideH w:val="single" w:sz="4"/><w:insideV w:val="single" w:sz="4"/></w:tblBorders></w:tblPr>""");
            sb.Append(TableRow(doc.Headers, isHeader: true));
            foreach (var row in doc.Rows)
                sb.Append(TableRow(Enumerable.Range(0, doc.Headers.Count).Select(i => i < row.Count ? row[i] : ""), isHeader: false));
            sb.Append("</w:tbl>");
        }

        sb.Append("</w:body></w:document>");
        return sb.ToString();
    }

    private static string Paragraph(string text, bool bold, int sizeHalfPts)
    {
        string esc = SecurityElement.Escape(text ?? "") ?? "";
        string bTag = bold ? "<w:b/>" : "";
        return $"<w:p><w:r><w:rPr>{bTag}<w:sz w:val=\"{sizeHalfPts}\"/></w:rPr><w:t xml:space=\"preserve\">{esc}</w:t></w:r></w:p>";
    }

    private static string TableRow(System.Collections.Generic.IEnumerable<string> cells, bool isHeader)
    {
        var sb = new StringBuilder("<w:tr>");
        foreach (var c in cells)
            sb.Append($"<w:tc>{Paragraph(c, isHeader, 18)}</w:tc>");
        sb.Append("</w:tr>");
        return sb.ToString();
    }

    private static void WriteEntry(ZipArchive zip, string entryName, string content)
    {
        var entry = zip.CreateEntry(entryName);
        using var sw = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        sw.Write(content);
    }
}
