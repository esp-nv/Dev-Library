using System.Text;
using System.Text.RegularExpressions;

namespace LinkUnifier;

public static class LogEntriesReportFormatter
{
    private static readonly Regex EntryPattern = new(
        @"^(?:\[(?<tag>[^\]]+)\]\s*)?\[(?<file>[^:\]]+):(?<line>\d+)\]\s*(?<body>.+)$",
        RegexOptions.Compiled);

    public static CategoryReportDocument Build(
        string slug,
        string categoryName,
        string title,
        string subtitle,
        IReadOnlyList<string> rawEntries,
        string emptyMessage)
    {
        if (rawEntries.Count == 0)
        {
            return new CategoryReportDocument
            {
                FileSlug = slug,
                CategoryName = categoryName,
                Title = title,
                Subtitle = subtitle,
                Headers = new List<string> { "Категория", "Записи" },
                Rows = new List<List<string>> { new() { categoryName, "0" } },
                FooterNote = emptyMessage,
                RawPreformattedBlocks = new List<string> { emptyMessage }
            };
        }

        var items = rawEntries.Select(entry =>
        {
            var m = EntryPattern.Match((entry ?? "").Trim());
            if (!m.Success)
            {
                return new
                {
                    HasPath = false,
                    Rel = "(Общи)",
                    Domain = "(Общи записи)",
                    Folder = "(Основна папка)",
                    Sub = "",
                    File = "(Списък)",
                    Tag = "",
                    Line = "",
                    Before = (entry ?? "").Trim(),
                    After = ""
                };
            }

            string rel = m.Groups["file"].Value.Replace('\\', '/').Trim('/');
            string[] parts = rel.Split('/', StringSplitOptions.RemoveEmptyEntries);
            string domain = parts.Length > 0 ? parts[0] : "(Корен)";
            string folder = parts.Length > 2 ? parts[1] : (parts.Length == 2 ? "(Основна папка)" : "(Корен)");
            string sub = parts.Length > 3
                ? string.Join("/", parts.Skip(2).Take(parts.Length - 3))
                : "";
            string file = parts.Length > 0 ? parts[^1] : rel;

            string body = m.Groups["body"].Value.Trim();
            int arrow = body.IndexOf(" -> ", StringComparison.Ordinal);
            string before = arrow >= 0 ? body[..arrow].Trim() : body;
            string after = arrow >= 0 ? body[(arrow + 4)..].Trim() : "";

            return new
            {
                HasPath = true,
                Rel = rel,
                Domain = domain,
                Folder = folder,
                Sub = sub,
                File = file,
                Tag = m.Groups["tag"].Value.Trim(),
                Line = m.Groups["line"].Value.Trim(),
                Before = before,
                After = after
            };
        }).ToList();

        var summaryHeaders = new List<string> { "Модул (Домейн) / Подпапка", "Файлове", "Записи", "Дял" };
        var summaryRows = new List<List<string>>();
        int total = Math.Max(1, items.Count);

        foreach (var dom in items.GroupBy(x => x.Domain).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            summaryRows.Add(new List<string>
            {
                dom.Key,
                $"{dom.Select(x => x.Rel).Distinct(StringComparer.OrdinalIgnoreCase).Count()} бр.",
                dom.Count().ToString(),
                $"{(dom.Count() * 100.0) / total:F1}%"
            });

            var subGroups = dom
                .GroupBy(x => string.IsNullOrEmpty(x.Sub) ? x.Folder : $"{x.Folder}/{x.Sub}")
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

            foreach (var sg in subGroups)
            {
                if (sg.Key is "(Основна папка)" or "(Корен)") continue;
                summaryRows.Add(new List<string>
                {
                    $"  ├─ {sg.Key}",
                    $"{sg.Select(x => x.Rel).Distinct(StringComparer.OrdinalIgnoreCase).Count()} бр.",
                    sg.Count().ToString(),
                    $"{(sg.Count() * 100.0) / total:F1}%"
                });
            }
        }

        summaryRows.Add(new List<string>
        {
            "ОБЩО",
            $"{items.Select(x => x.Rel).Distinct(StringComparer.OrdinalIgnoreCase).Count()} бр.",
            items.Count.ToString(),
            "100.0%"
        });

        var sb = new StringBuilder();
        foreach (var dom in items.GroupBy(x => x.Domain).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            sb.AppendLine(new string('=', 105));
            sb.AppendLine($"МОДУЛ (ДОМЕЙН): {dom.Key} ({dom.Count()} бр.)");
            sb.AppendLine(new string('=', 105));

            foreach (var folderGrp in dom.GroupBy(x => x.Folder).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
            {
                sb.AppendLine();
                sb.AppendLine($"  ПАПКА: {folderGrp.Key} ({folderGrp.Count()} бр.)");
                sb.AppendLine("  " + new string('-', 103));

                foreach (var subGrp in folderGrp.GroupBy(x => x.Sub).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrEmpty(subGrp.Key))
                        sb.AppendLine($"    Подпапка: {subGrp.Key} ({subGrp.Count()} бр.)");

                    foreach (var fg in subGrp.GroupBy(x => new { x.File, x.Rel }).OrderBy(g => g.Key.File, StringComparer.OrdinalIgnoreCase))
                    {
                        var fileItems = fg.ToList();
                        sb.AppendLine();
                        sb.AppendLine($"    Файл: {fg.Key.File} ({fileItems.Count} бр.)");
                        sb.AppendLine("    " + new string('-', 99));

                        for (int i = 0; i < fileItems.Count; i++)
                        {
                            var x = fileItems[i];
                            string tagPart = string.IsNullOrEmpty(x.Tag) ? "" : $" [{x.Tag}]";
                            string linePart = string.IsNullOrEmpty(x.Line) ? "Запис" : $"Ред {x.Line}";
                            sb.AppendLine($"    {linePart}{tagPart}");
                            sb.AppendLine($"      Преди: {x.Before}");
                            if (!string.IsNullOrEmpty(x.After))
                                sb.AppendLine($"      След:  {x.After}");

                            if (i < fileItems.Count - 1)
                                sb.AppendLine("    " + new string('-', 99));
                        }

                        sb.AppendLine("    " + new string('-', 99));
                    }
                }
            }
            sb.AppendLine();
        }

        return new CategoryReportDocument
        {
            FileSlug = slug,
            CategoryName = categoryName,
            Title = title,
            Subtitle = subtitle,
            Headers = summaryHeaders,
            Rows = summaryRows,
            FooterNote = $"Общо записи: {items.Count}",
            RawPreformattedBlocks = new List<string> { sb.ToString() }
        };
    }
}
