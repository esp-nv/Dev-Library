using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace LinkUnifier;

public abstract class BaseReportWriter
{
    protected static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
    protected static readonly CultureInfo BgCulture = new("bg-BG");

    protected string GetBulgarianTimestamp()
        => DateTime.Now.ToString("dddd, yyyy-MM-dd HH:mm:ss", BgCulture);

    protected string GetIsoTimestamp()
        => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    protected void AppendBannerHeader(StringBuilder sb, string title)
    {
        sb.AppendLine("================================================================================");
        sb.AppendLine(title);
        sb.AppendLine("================================================================================");
    }

    protected void WriteListReport(string filePath, string header, IEnumerable<string> lines, string emptyMessage, Encoding? encoding = null)
    {
        var sb = new StringBuilder();
        AppendBannerHeader(sb, header);

        var items = lines.ToList();
        if (items.Count == 0)
            sb.AppendLine(emptyMessage);
        else
            foreach (var item in items)
                sb.AppendLine(item);

        SaveReportFile(filePath, sb.ToString(), encoding);
    }

    protected void SaveReportFile(string filePath, string content, Encoding? encoding = null)
    {
        string? dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(filePath, content, encoding ?? Utf8NoBom);
    }
}
