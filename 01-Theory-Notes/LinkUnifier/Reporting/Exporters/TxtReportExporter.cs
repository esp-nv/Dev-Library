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
        sb.AppendLine(new string('=', 110));
        sb.AppendLine(doc.Title);
        if (!string.IsNullOrWhiteSpace(doc.Subtitle)) sb.AppendLine(doc.Subtitle);
        sb.AppendLine(new string('=', 110));

        if (doc.Rows.Count == 0)
        {
            sb.AppendLine(string.IsNullOrWhiteSpace(doc.FooterNote) ? "Няма записи." : doc.FooterNote);
        }
        else if (doc.Headers.Count > 0)
        {
            int[] widths = Enumerable.Range(0, doc.Headers.Count)
                .Select(c => Math.Max(doc.Headers[c].Length, doc.Rows.Max(r => c < r.Count ? r[c].Length : 0)))
                .ToArray();

            string FormatLine(System.Collections.Generic.IReadOnlyList<string> cells) =>
                string.Join(" | ", Enumerable.Range(0, widths.Length)
                    .Select(i => (i < cells.Count ? cells[i] : "").PadRight(widths[i])));

            string headerLine = FormatLine(doc.Headers);
            sb.AppendLine(headerLine);
            sb.AppendLine(new string('-', headerLine.Length));
            foreach (var row in doc.Rows)
                sb.AppendLine(FormatLine(row));
            sb.AppendLine(new string('-', headerLine.Length));
        }

        File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
        return outPath;
    }
}
