using System.Text;

namespace LinkUnifier;

public sealed class TxtReportExporter : IReportExporter
{
    public string FormatFolder => "txt";
    public string Extension => ".txt";

    public string Export(CategoryReportDocument doc, string reportsRootDir)
    {
        string dir = Path.Combine(reportsRootDir, FormatFolder);
        Directory.CreateDirectory(dir);
        string outPath = Path.Combine(dir, doc.FileSlug + Extension);

        var sb = new StringBuilder();
        sb.AppendLine(new string('=', 105));
        sb.AppendLine(doc.Title);
        if (!string.IsNullOrWhiteSpace(doc.Subtitle)) sb.AppendLine(doc.Subtitle);
        sb.AppendLine(new string('=', 105));

        if (doc.Rows.Count == 0 && doc.RawPreformattedBlocks.Count == 0)
        {
            sb.AppendLine(string.IsNullOrWhiteSpace(doc.FooterNote) ? "Няма записи." : doc.FooterNote);
        }
        else if (doc.Headers.Count > 0 && doc.Rows.Count > 0)
        {
            int maxColWidth = doc.Headers.Count <= 3 ? 65 : 42;
            int[] widths = Enumerable.Range(0, doc.Headers.Count)
                .Select(c => Math.Min(maxColWidth, Math.Max(doc.Headers[c].Length, doc.Rows.Max(r => c < r.Count ? r[c].Length : 0))))
                .ToArray();

            string headerLine = string.Join(" | ", Enumerable.Range(0, widths.Length)
                .Select(i => PadOrWrap(doc.Headers[i], widths[i])[0]));
            sb.AppendLine(headerLine);
            sb.AppendLine(new string('-', headerLine.Length));

            foreach (var row in doc.Rows)
            {
                var wrappedCols = Enumerable.Range(0, widths.Length)
                    .Select(i => PadOrWrap(i < row.Count ? row[i] : "", widths[i]))
                    .ToList();

                int maxLines = wrappedCols.Max(c => c.Count);
                for (int lineIdx = 0; lineIdx < maxLines; lineIdx++)
                {
                    sb.AppendLine(string.Join(" | ", Enumerable.Range(0, widths.Length)
                        .Select(colIdx => lineIdx < wrappedCols[colIdx].Count
                            ? wrappedCols[colIdx][lineIdx]
                            : new string(' ', widths[colIdx]))));
                }
            }
            sb.AppendLine(new string('-', headerLine.Length));
        }

        foreach (var block in doc.RawPreformattedBlocks)
        {
            if (string.IsNullOrWhiteSpace(block)) continue;
            sb.AppendLine();
            sb.AppendLine(block.TrimEnd());
        }

        File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
        return outPath;
    }

    private static List<string> PadOrWrap(string text, int width)
    {
        text = (text ?? "").Replace("\r", "").Replace("\n", " ");
        if (text.Length <= width) return new List<string> { text.PadRight(width) };

        var result = new List<string>();
        for (int i = 0; i < text.Length; i += width)
        {
            string chunk = text.Substring(i, Math.Min(width, text.Length - i));
            result.Add(chunk.PadRight(width));
        }
        return result;
    }
}
