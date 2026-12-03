using System.Text;

namespace LinkUnifier;

public sealed class PdfReportExporter : IReportExporter
{
    public string FormatFolder => "pdf";
    public string Extension => ".pdf";

    public string Export(CategoryReportDocument doc, string reportsRootDir)
    {
        string dir = Path.Combine(reportsRootDir, FormatFolder);
        Directory.CreateDirectory(dir);
        string outPath = Path.Combine(dir, doc.FileSlug + Extension);

        var lines = BuildTableLines(doc);
        WriteSimplePdf(outPath, lines);
        return outPath;
    }

    private static List<string> BuildTableLines(CategoryReportDocument doc)
    {
        var lines = new List<string>
        {
            ToPdfSafeAscii(doc.Title),
            new string('=', 155)
        };
        if (!string.IsNullOrWhiteSpace(doc.Subtitle))
        {
            lines.Add(ToPdfSafeAscii(doc.Subtitle));
            lines.Add(new string('-', 155));
        }

        if (doc.Rows.Count == 0 && doc.RawPreformattedBlocks.Count == 0)
        {
            lines.Add(ToPdfSafeAscii(string.IsNullOrWhiteSpace(doc.FooterNote) ? "No records." : doc.FooterNote));
            return lines;
        }

        if (doc.Headers.Count > 0 && doc.Rows.Count > 0)
        {
            int maxW = doc.Headers.Count <= 3 ? 75 : 42;
            int[] widths = Enumerable.Range(0, doc.Headers.Count)
                .Select(c => Math.Min(maxW, Math.Max(ToPdfSafeAscii(doc.Headers[c]).Length,
                    doc.Rows.Max(r => c < r.Count ? ToPdfSafeAscii(r[c]).Length : 0))))
                .ToArray();

            string FormatLine(IReadOnlyList<string> cells) =>
                string.Join(" | ", Enumerable.Range(0, widths.Length).Select(i =>
                {
                    string val = i < cells.Count ? ToPdfSafeAscii(cells[i]) : "";
                    if (val.Length > widths[i]) val = val[..(widths[i] - 1)] + ".";
                    return val.PadRight(widths[i]);
                }));

            string hdr = FormatLine(doc.Headers);
            lines.Add(hdr);
            lines.Add(new string('-', hdr.Length));
            foreach (var r in doc.Rows)
                lines.Add(FormatLine(r));
        }

        foreach (var block in doc.RawPreformattedBlocks)
        {
            if (string.IsNullOrWhiteSpace(block)) continue;
            lines.Add("");
            foreach (var rawLine in block.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
            {
                string safe = ToPdfSafeAscii(rawLine);
                if (safe.Length <= 165)
                {
                    lines.Add(safe);
                }
                else
                {
                    for (int i = 0; i < safe.Length; i += 165)
                        lines.Add(safe.Substring(i, Math.Min(165, safe.Length - i)));
                }
            }
        }

        return lines;
    }

    private static void WriteSimplePdf(string path, List<string> allLines)
    {
        const int linesPerPage = 52;
        var pages = allLines.Chunk(linesPerPage).ToList();
        if (pages.Count == 0) pages.Add(new[] { "Empty report" });

        var objects = new List<string>();
        objects.Add("<< /Type /Catalog /Pages 2 0 R >>");

        int firstPageObjId = 4;
        var kidsRefs = string.Join(" ", Enumerable.Range(0, pages.Count).Select(p => $"{firstPageObjId + p * 2} 0 R"));
        objects.Add($"<< /Type /Pages /Kids [ {kidsRefs} ] /Count {pages.Count} >>");
        objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Courier >>");

        for (int p = 0; p < pages.Count; p++)
        {
            int pageId = firstPageObjId + p * 2;
            int contentId = pageId + 1;
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 595] /Resources << /Font << /F1 3 0 R >> >> /Contents {contentId} 0 R >>");

            var streamSb = new StringBuilder();
            streamSb.AppendLine("BT /F1 6.8 Tf 20 572 Td 9.8 TL");
            foreach (var line in pages[p])
            {
                string escaped = line.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
                streamSb.AppendLine($"({escaped}) Tj T*");
            }
            streamSb.AppendLine("ET");
            string streamBody = streamSb.ToString();
            objects.Add($"<< /Length {Encoding.ASCII.GetByteCount(streamBody)} >>\nstream\n{streamBody}endstream");
        }

        using var ms = new MemoryStream();
        using var sw = new StreamWriter(ms, Encoding.ASCII, leaveOpen: true);
        sw.Write("%PDF-1.4\n");
        sw.Flush();

        var offsets = new List<long> { 0 };
        for (int i = 0; i < objects.Count; i++)
        {
            offsets.Add(ms.Position);
            sw.Write($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
            sw.Flush();
        }

        long xrefPos = ms.Position;
        sw.Write($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        for (int i = 1; i < offsets.Count; i++)
            sw.Write($"{offsets[i]:D10} 00000 n \n");

        sw.Write($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefPos}\n%%EOF");
        sw.Flush();
        File.WriteAllBytes(path, ms.ToArray());
    }

    private static string ToPdfSafeAscii(string input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        var map = new Dictionary<char, string>
        {
            ['а'] = "a",
            ['б'] = "b",
            ['в'] = "v",
            ['г'] = "g",
            ['д'] = "d",
            ['е'] = "e",
            ['ж'] = "zh",
            ['з'] = "z",
            ['и'] = "i",
            ['й'] = "y",
            ['к'] = "k",
            ['л'] = "l",
            ['м'] = "m",
            ['н'] = "n",
            ['о'] = "o",
            ['п'] = "p",
            ['р'] = "r",
            ['с'] = "s",
            ['т'] = "t",
            ['у'] = "u",
            ['ф'] = "f",
            ['х'] = "h",
            ['ц'] = "ts",
            ['ч'] = "ch",
            ['ш'] = "sh",
            ['щ'] = "sht",
            ['ъ'] = "a",
            ['ь'] = "y",
            ['ю'] = "yu",
            ['я'] = "ya",
            ['А'] = "A",
            ['Б'] = "B",
            ['В'] = "V",
            ['Г'] = "G",
            ['Д'] = "D",
            ['Е'] = "E",
            ['Ж'] = "Zh",
            ['З'] = "Z",
            ['И'] = "I",
            ['Й'] = "Y",
            ['К'] = "K",
            ['Л'] = "L",
            ['М'] = "M",
            ['Н'] = "N",
            ['О'] = "O",
            ['П'] = "P",
            ['Р'] = "R",
            ['С'] = "S",
            ['Т'] = "T",
            ['У'] = "U",
            ['Ф'] = "F",
            ['Х'] = "H",
            ['Ц'] = "Ts",
            ['Ч'] = "Ch",
            ['Ш'] = "Sh",
            ['Щ'] = "Sht",
            ['Ъ'] = "A",
            ['Ь'] = "Y",
            ['Ю'] = "Yu",
            ['Я'] = "Ya"
        };
        var sb = new StringBuilder(input.Length);
        foreach (char ch in input)
        {
            if (map.TryGetValue(ch, out var tr)) sb.Append(tr);
            else if (ch >= 32 && ch <= 126) sb.Append(ch);
        }
        return sb.ToString();
    }
}
