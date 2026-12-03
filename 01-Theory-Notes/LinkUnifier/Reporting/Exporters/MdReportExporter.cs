using System.Text;

namespace LinkUnifier;

public sealed class MdReportExporter : IReportExporter
{
    public string FormatFolder => "md";
    public string Extension => ".md";

    public string Export(CategoryReportDocument doc, string reportsRootDir)
    {
        string dir = Path.Combine(reportsRootDir, FormatFolder);
        Directory.CreateDirectory(dir);
        string outPath = Path.Combine(dir, doc.FileSlug + Extension);

        var sb = new StringBuilder();
        sb.AppendLine($"# {doc.Title}");
        if (!string.IsNullOrWhiteSpace(doc.Subtitle)) sb.AppendLine($"\n> {doc.Subtitle}");
        sb.AppendLine();

        if (doc.Rows.Count == 0 && doc.RawPreformattedBlocks.Count == 0)
        {
            sb.AppendLine(string.IsNullOrWhiteSpace(doc.FooterNote) ? "_Няма записи._" : doc.FooterNote);
        }
        else if (doc.Headers.Count > 0 && doc.Rows.Count > 0)
        {
            sb.AppendLine("| " + string.Join(" | ", doc.Headers.Select(EscapeMd)) + " |");
            sb.AppendLine("| " + string.Join(" | ", doc.Headers.Select(_ => "---")) + " |");
            foreach (var row in doc.Rows)
                sb.AppendLine("| " + string.Join(" | ", Enumerable.Range(0, doc.Headers.Count)
                    .Select(i => EscapeMd(i < row.Count ? row[i] : ""))) + " |");
        }

        foreach (var block in doc.RawPreformattedBlocks)
        {
            if (string.IsNullOrWhiteSpace(block)) continue;
            sb.AppendLine();
            AppendBlockAsMarkdown(sb, block);
        }

        File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
        return outPath;
    }

    private static void AppendBlockAsMarkdown(StringBuilder sb, string block)
    {
        bool inTable = false;
        bool headerWritten = false;

        foreach (var rawLine in block.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
        {
            string trimmed = rawLine.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;

            if (trimmed.All(c => c == '=' || c == '-'))
            {
                if (inTable && headerWritten)
                {
                    inTable = false;
                    headerWritten = false;
                    sb.AppendLine();
                }
                continue;
            }

            if (trimmed.Contains('|'))
            {
                var cells = rawLine.Split('|').Select(c => EscapeMd(c.Trim())).ToList();
                if (cells.All(string.IsNullOrEmpty)) continue;

                sb.AppendLine("| " + string.Join(" | ", cells) + " |");
                if (!headerWritten)
                {
                    sb.AppendLine("| " + string.Join(" | ", cells.Select(_ => "---")) + " |");
                    headerWritten = true;
                }
                inTable = true;
            }
            else
            {
                inTable = false;
                headerWritten = false;
                sb.AppendLine($"\n### {trimmed}\n");
            }
        }
    }

    private static string EscapeMd(string s) => (s ?? "").Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
}
