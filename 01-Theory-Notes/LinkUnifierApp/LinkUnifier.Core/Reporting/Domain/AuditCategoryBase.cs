using System.Text;

namespace LinkUnifier;

/// <summary>
/// Абстрактен базов клас за всички одитни категории с проблемни списъци.
/// Генерира единен отчет: отгоре съкратен преглед по модули/подпапки (вкл. при 0 проблема),
/// а отдолу детайлни таблици групирани по Модул -> Папка -> Подпапка (брой) -> Файл.
/// </summary>
public abstract class AuditCategoryBase : IHealthScoredCategory
{
    public abstract string Slug { get; }
    public abstract string DisplayName { get; }
    public abstract string GroupName { get; }
    protected abstract string ReportTitlePrefix { get; }
    protected abstract string[] TableHeaders { get; }
    protected abstract string EmptyMessage { get; }

    public int ProblemCount { get; protected set; }
    public int TotalCount { get; protected set; }
    public IReadOnlyList<string[]> DetailRows { get; protected set; } = Array.Empty<string[]>();

    public double HealthPercent
    {
        get
        {
            if (TotalCount <= 0) return 100.0;
            int healthy = Math.Max(0, Math.Min(TotalCount - ProblemCount, TotalCount));
            return (healthy * 100.0) / TotalCount;
        }
    }

    public bool IsConsistent => DetailRows.Count == ProblemCount;

    public virtual CategoryReportDocument ToReportDocument(string timestamp)
    {


        var summaryHeaders = new List<string>
        {
            "Модул (Домейн) / Подпапка",
            "Засегнати елементи",
            "Проблеми",
            "Дял от проблемите",
            "Статус"
        };
        var summaryRows = new List<List<string>>();

        if (DetailRows.Count == 0)
        {
            summaryRows.Add(new List<string>
            {
                DisplayName,
                "0 бр.",
                "0",
                "0.0%",
                $"OK ({HealthPercent:F1}%)"
            });

            return new CategoryReportDocument
            {
                FileSlug = Slug,
                CategoryName = DisplayName,
                Title = $"{ReportTitlePrefix} — {timestamp}",
                Subtitle = $"Категория: {DisplayName} | Проблемни: 0 / Общо: {TotalCount} | Здраве: {HealthPercent:F1}%",
                Headers = summaryHeaders,
                Rows = summaryRows,
                FooterNote = EmptyMessage,
                RawPreformattedBlocks = new List<string> { EmptyMessage }
            };
        }

        // Групиране по Модул (Домейн) -> Папка -> Подпапка -> Файл
        var parsedItems = DetailRows.Select(r =>
        {
            string rawPath = (r.Length > 0 ? r[0] : "").Replace('\\', '/');
            var parts = rawPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            string domain = parts.Length > 0 ? parts[0] : "(Корен)";
            string folder = parts.Length > 2 ? parts[1] : (parts.Length == 2 ? "(Основна папка)" : "(Корен)");
            string subFolder = parts.Length > 3 ? string.Join("/", parts.Skip(2).Take(parts.Length - 3)) : "";
            string fileName = parts.Length > 0 ? parts[^1] : rawPath;
            return new { RawPath = rawPath, Domain = domain, Folder = folder, SubFolder = subFolder, FileName = fileName, Row = r };
        }).ToList();

        int totalProblemsInRows = Math.Max(1, parsedItems.Count);

        // 1. Съкратена таблица отгоре (по Модул / Подпапка)
        foreach (var domGrp in parsedItems.GroupBy(x => x.Domain).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            int distinctFiles = domGrp.Select(x => x.RawPath).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            double domShare = (domGrp.Count() * 100.0) / totalProblemsInRows;

            summaryRows.Add(new List<string>
            {
                domGrp.Key,
                $"{distinctFiles} бр.",
                domGrp.Count().ToString(),
                $"{domShare:F1}%",
                "Засегнат"
            });

            var subGroups = domGrp
                .GroupBy(x => string.IsNullOrEmpty(x.SubFolder) ? x.Folder : $"{x.Folder}/{x.SubFolder}")
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

            foreach (var sg in subGroups)
            {
                if (sg.Key == "(Основна папка)" || sg.Key == "(Корен)") continue;
                int subFiles = sg.Select(x => x.RawPath).Distinct(StringComparer.OrdinalIgnoreCase).Count();
                double subShare = (sg.Count() * 100.0) / totalProblemsInRows;

                summaryRows.Add(new List<string>
                {
                    $"  ├─ {sg.Key}",
                    $"{subFiles} бр.",
                    sg.Count().ToString(),
                    $"{subShare:F1}%",
                    "Засегнат"
                });
            }
        }

        summaryRows.Add(new List<string>
        {
            "ОБЩО ЗА КАТЕГОРИЯТА",
            $"{parsedItems.Select(x => x.RawPath).Distinct(StringComparer.OrdinalIgnoreCase).Count()} бр.",
            ProblemCount.ToString(),
            "100.0%",
            $"Здраве: {HealthPercent:F1}%"
        });

        // 2. Детайлни групирани таблици отдолу: Модул -> Папка -> Подпапка (брой) -> Файл -> Таблица без колоната за път
        var sb = new StringBuilder();
        bool hasSubColumns = TableHeaders.Length > 1;
        string[] subHeaders = hasSubColumns ? TableHeaders.Skip(1).ToArray() : new[] { "#", "Елемент" };

        foreach (var domGrp in parsedItems.GroupBy(x => x.Domain).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            sb.AppendLine(new string('=', 105));
            sb.AppendLine($"МОДУЛ (ДОМЕЙН): {domGrp.Key} ({domGrp.Count()} бр.)");
            sb.AppendLine(new string('=', 105));

            if (!hasSubColumns)
            {
                // Списъчни категории (напр. 05-empty-folders, 05b-missing-readme, 05c-unindexed, 07a/b/c)
                foreach (var folderGrp in domGrp.GroupBy(x => new { x.Folder, x.SubFolder }).OrderBy(g => g.Key.Folder).ThenBy(g => g.Key.SubFolder))
                {
                    string subLabel = string.IsNullOrEmpty(folderGrp.Key.SubFolder) ? "няма" : folderGrp.Key.SubFolder;
                    sb.AppendLine();
                    sb.AppendLine($"Папка: {folderGrp.Key.Folder} -> Подпапка: {subLabel} ({folderGrp.Count()} бр.)");
                    sb.AppendLine(new string('-', 95));
                    int idx = 1;
                    foreach (var item in folderGrp.OrderBy(x => x.FileName, StringComparer.OrdinalIgnoreCase))
                    {
                        sb.AppendLine($"  {idx,3}. {item.FileName}");
                        idx++;
                    }
                }
                sb.AppendLine();
                continue;
            }

            // Таблични категории (04b-broken-anchors, 04-wrong-relative-paths, 09-missing-target-files)
            var folderGroups = domGrp
                .GroupBy(x => x.Folder, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

            foreach (var folderGrp in folderGroups)
            {
                sb.AppendLine();
                sb.AppendLine($"  ПАПКА: {folderGrp.Key} ({folderGrp.Count()} бр.)");
                sb.AppendLine("  " + new string('-', 103));

                var subGroups = folderGrp
                    .GroupBy(x => x.SubFolder, StringComparer.OrdinalIgnoreCase)
                    .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

                foreach (var subGrp in subGroups)
                {
                    if (!string.IsNullOrEmpty(subGrp.Key))
                    {
                        sb.AppendLine($"    Подпапка: {subGrp.Key} ({subGrp.Count()} бр.)");
                    }

                    var fileGroups = subGrp
                        .GroupBy(x => new { x.FileName, x.RawPath })
                        .OrderBy(g => g.Key.FileName, StringComparer.OrdinalIgnoreCase);

                    foreach (var fg in fileGroups)
                    {
                        sb.AppendLine();
                        sb.AppendLine($"    Файл: {fg.Key.FileName} ({fg.Count()} бр.)");

                        var fileRows = fg.Select(x => x.Row.Skip(1).ToArray()).ToList();
                        AppendCompactSubTable(sb, subHeaders, fileRows);
                    }
                }
            }
            sb.AppendLine();
        }

        return new CategoryReportDocument
        {
            FileSlug = Slug,
            CategoryName = DisplayName,
            Title = $"{ReportTitlePrefix} — {timestamp}",
            Subtitle = $"Категория: {DisplayName} | Проблемни: {ProblemCount} / Общо: {TotalCount} | Здраве: {HealthPercent:F1}%",
            Headers = summaryHeaders,
            Rows = summaryRows,
            FooterNote = $"Общо записи: {DetailRows.Count}",
            RawPreformattedBlocks = new List<string> { sb.ToString() }
        };
    }

    private static void AppendCompactSubTable(StringBuilder sb, string[] headers, List<string[]> rows)
    {
        int[] maxCap = headers.Length == 3 ? new[] { 6, 48, 45 } : new[] { 35, 35, 35 };
        int[] widths = Enumerable.Range(0, headers.Length)
            .Select(c =>
            {
                int cap = c < maxCap.Length ? maxCap[c] : 40;
                int dataMax = rows.Count == 0 ? 0 : rows.Max(r => c < r.Length ? r[c].Length : 0);
                return Math.Min(cap, Math.Max(headers[c].Length, dataMax));
            })
            .ToArray();

        string headerLine = string.Join(" | ", Enumerable.Range(0, widths.Length)
            .Select(i => headers[i].PadRight(widths[i])));
        string rowSeparator = string.Join("-+-", widths.Select(w => new string('-', w)));

        sb.AppendLine(new string('-', headerLine.Length));
        sb.AppendLine(headerLine);
        sb.AppendLine(new string('-', headerLine.Length));

        for (int rIdx = 0; rIdx < rows.Count; rIdx++)
        {
            var row = rows[rIdx];
            var wrappedCols = Enumerable.Range(0, widths.Length)
                .Select(i => WrapCell(i < row.Length ? row[i] : "", widths[i]))
                .ToList();

            int maxLines = wrappedCols.Max(c => c.Count);
            for (int lineIdx = 0; lineIdx < maxLines; lineIdx++)
            {
                sb.AppendLine(string.Join(" | ", Enumerable.Range(0, widths.Length)
                    .Select(colIdx => lineIdx < wrappedCols[colIdx].Count
                        ? wrappedCols[colIdx][lineIdx]
                        : new string(' ', widths[colIdx]))));
            }

            if (rIdx < rows.Count - 1)
                sb.AppendLine(rowSeparator);
        }
        sb.AppendLine(new string('-', headerLine.Length));
    }

    private static List<string> WrapCell(string text, int width)
    {
        text = (text ?? "").Replace("\r", "").Replace("\n", " ");
        if (text.Length <= width) return new List<string> { text.PadRight(width) };

        var lines = new List<string>();
        for (int i = 0; i < text.Length; i += width)
        {
            string chunk = text.Substring(i, Math.Min(width, text.Length - i));
            lines.Add(chunk.PadRight(width));
        }
        return lines;
    }
}
