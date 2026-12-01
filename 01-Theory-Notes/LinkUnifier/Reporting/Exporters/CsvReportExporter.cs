using System.Text;

namespace LinkUnifier;

public sealed class CsvReportExporter : IReportExporter
{
    public string FormatFolder => "csv";
    public string Extension => ".csv";

    public string Export(CategoryReportDocument doc, string reportsRootDir)
    {
        string dir = Path.Combine(reportsRootDir, FormatFolder);
        Directory.CreateDirectory(dir);
        string outPath = Path.Combine(dir, doc.FileSlug + Extension);

        var sb = new StringBuilder();
        if (doc.Headers.Count > 0)
            sb.AppendLine(string.Join(";", doc.Headers.Select(EscapeCsv)));

        foreach (var row in doc.Rows)
            sb.AppendLine(string.Join(";", Enumerable.Range(0, doc.Headers.Count)
                .Select(i => EscapeCsv(i < row.Count ? row[i] : ""))));

        File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        return outPath;
    }

    private static string EscapeCsv(string s)
    {
        string v = (s ?? "").Replace("\"", "\"\"");
        return $"\"{v}\"";
    }
}
