using System.Text;

namespace LinkUnifier;

public static class GroupedAuditReportFormatter
{
    public static CategoryReportDocument Build(
        string timestamp,
        IReadOnlyList<IReadOnlyList<string>> flatRows)
    {
        var items = flatRows
            .Where(r => r.Count >= 7)
            .Select(r =>
            {
                string rel = (r[2] ?? "").Replace('\\', '/').Trim('/');
                string[] parts = rel.Split('/', StringSplitOptions.RemoveEmptyEntries);
                string domain = parts.Length > 0 ? parts[0] : "(Корен)";
                string folder = parts.Length > 2 ? parts[1] : (parts.Length == 2 ? "(Основна папка)" : "(Корен)");
                string sub = parts.Length > 3
                    ? string.Join("/", parts.Skip(2).Take(parts.Length - 3))
                    : "";
                string file = parts.Length > 0 ? parts[^1] : rel;

                return new
                {
                    Rel = rel,
                    Domain = domain,
                    Folder = folder,
                    Sub = sub,
                    File = file,
                    Type = r[1].Trim(),
                    Line = r[3].Trim(),
                    Original = r[4].Trim(),
                    Suggestion = r[5].Trim(),
                    Reason = r[6].Trim()
                };
            })
            .ToList();

        var summaryHeaders = new List<string> { "Модул (Домейн) / Подпапка", "Файлове", "Проблеми" };
        var summaryRows = new List<List<string>>();

        foreach (var dom in items.GroupBy(x => x.Domain).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            summaryRows.Add(new List<string>
            {
                dom.Key,
                $"{dom.Select(x => x.Rel).Distinct(StringComparer.OrdinalIgnoreCase).Count()} бр.",
                dom.Count().ToString()
            });

            var subGroups = dom
                .GroupBy(x => string.IsNullOrEmpty(x.Sub) ? x.Folder : $"{x.Folder}/{x.Sub}")
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

            foreach (var sg in subGroups)
            {
                if (sg.Key == "(Основна папка)" || sg.Key == "(Корен)") continue;
                summaryRows.Add(new List<string>
                {
                    $"  ├─ {sg.Key}",
                    $"{sg.Select(x => x.Rel).Distinct(StringComparer.OrdinalIgnoreCase).Count()} бр.",
                    sg.Count().ToString()
                });
            }
        }

        summaryRows.Add(new List<string>
        {
            "ОБЩО",
            $"{items.Select(x => x.Rel).Distinct(StringComparer.OrdinalIgnoreCase).Count()} бр.",
            items.Count.ToString()
        });

        var sb = new StringBuilder();
        foreach (var dom in items.GroupBy(x => x.Domain).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            sb.AppendLine(new string('=', 105));
            sb.AppendLine($"МОДУЛ (ДОМЕЙН): {dom.Key} ({dom.Count()} бр.)");
            sb.AppendLine(new string('=', 105));

            var folderGroups = dom
                .GroupBy(x => x.Folder, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

            foreach (var folderGrp in folderGroups)
            {
                sb.AppendLine();
                sb.AppendLine($"  ПАПКА: {folderGrp.Key} ({folderGrp.Count()} бр.)");
                sb.AppendLine("  " + new string('-', 103));

                var subGroups = folderGrp
                    .GroupBy(x => x.Sub, StringComparer.OrdinalIgnoreCase)
                    .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

                foreach (var subGrp in subGroups)
                {
                    if (!string.IsNullOrEmpty(subGrp.Key))
                        sb.AppendLine($"    Подпапка: {subGrp.Key} ({subGrp.Count()} бр.)");

                    var fileGroups = subGrp
                        .GroupBy(x => new { x.File, x.Rel })
                        .OrderBy(g => g.Key.File, StringComparer.OrdinalIgnoreCase);

                    foreach (var fg in fileGroups)
                    {
                        var fileItems = fg.ToList();
                        sb.AppendLine();
                        sb.AppendLine($"    Файл: {fg.Key.File} ({fileItems.Count} бр.)");
                        sb.AppendLine("    " + new string('-', 99));

                        for (int idx = 0; idx < fileItems.Count; idx++)
                        {
                            var x = fileItems[idx];
                            sb.AppendLine($"    Ред {x.Line,-4} | {x.Type,-10} | {x.Reason}");
                            sb.AppendLine($"             Линк:   {x.Original}");
                            if (!string.IsNullOrWhiteSpace(x.Suggestion))
                                sb.AppendLine($"             Предл.: {x.Suggestion}");

                            if (idx < fileItems.Count - 1)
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
            FileSlug = "04-grouped-audit-report",
            CategoryName = "Групиран одит по файл",
            Title = $"ГРУПИРАН ОДИТ ПО ФАЙЛ ({items.Count} бр.) — {timestamp}",
            Subtitle = "Отгоре: съкратено по модули/подпапки | Отдолу: МОДУЛ -> ПАПКА -> Подпапка -> Файл",
            Headers = summaryHeaders,
            Rows = summaryRows,
            FooterNote = items.Count == 0 ? "Няма открити счупени пътища или #anchor котви." : $"Общо записи: {items.Count}",
            RawPreformattedBlocks = items.Count == 0 ? new List<string>() : new List<string> { sb.ToString() }
        };
    }
}
