namespace LinkUnifier;

public static class AuditScopeAndCategoryFilter
{
    public static void RunFilterByCategories(
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        ref FolderNode? rootTree)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();
        var snapshot = EnsureFreshSnapshot(paths, stats, cfg, ref rootTree);

        while (true)
        {
            writer.WriteLine();
            writer.WriteLine("=====================================================================================");
            writer.WriteLine("🏷️  ОДИТ ПО КАТЕГОРИИ — ИЗБЕРИ КАТЕГОРИЯ ЗА ФИЛТРИРАНЕ");
            writer.WriteLine("=====================================================================================");
            for (int i = 0; i < snapshot.AllCategories.Count; i++)
            {
                var cat = snapshot.AllCategories[i];
                string badge = cat.ProblemCount == 0 ? "✅" : "⚠️";
                writer.WriteLine($"  {i + 1,2}. {badge} {cat.DisplayName,-36} | Проблемни: {cat.ProblemCount,4} | Здраве: {cat.HealthPercent,5:F1}% ({cat.Slug})");
            }
            writer.WriteLine("-------------------------------------------------------------------------------------");
            writer.WriteLine("  * Въведи номер (напр. 1), няколко с запетая (напр. 1,3), 'all' за всички или 0 за назад");
            writer.Write("👉 Избор на категории: ");

            string raw = (reader.ReadLine() ?? "").Trim();
            if (raw == "0" || string.IsNullOrEmpty(raw)) return;

            var selected = ParseCategorySelection(raw, snapshot.AllCategories);
            if (selected.Count == 0)
            {
                writer.WriteLine("⚠️ Невалиден избор на категории.");
                continue;
            }

            writer.Write("👉 Изглед: [1] Съкратен (по модули/подпапки) | [2] Пълен (всички редове/детайли) [1/2]: ");
            string mode = (reader.ReadLine() ?? "").Trim();
            bool fullDetail = mode == "2";

            writer.WriteLine();
            foreach (var cat in selected)
                PrintCategoryFiltered(cat, fullDetail, writer);
        }
    }

    public static void RunFilterByScope(
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        ref FolderNode? rootTree)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();
        var snapshot = EnsureFreshSnapshot(paths, stats, cfg, ref rootTree);
        FolderNode current = rootTree!;

        while (true)
        {
            string currentRel = NormalizeRel(current.RelativePath);
            string displayScope = string.IsNullOrEmpty(currentRel) ? "(Корен на библиотеката)" : currentRel;
            int scopeProblems = CountScopeProblems(snapshot, currentRel, isExactFile: false);

            writer.WriteLine();
            writer.WriteLine("=====================================================================================");
            writer.WriteLine($"📂 НАВИГАЦИЯ ПО ДОМЕЙН / ПАПКА / ФАЙЛ — Текущ обхват: {displayScope}");
            writer.WriteLine($"   Общо проблеми в този обхват (по всички категории): {scopeProblems}");
            writer.WriteLine("=====================================================================================");

            var navEntries = new List<(bool IsFolder, FolderNode? Folder, LessonNode? Lesson, string Label, int Problems)>();

            foreach (var sub in current.SubFolders.OrderBy(f => f.FolderName, StringComparer.OrdinalIgnoreCase))
            {
                string subRel = NormalizeRel(sub.RelativePath);
                int pCount = CountScopeProblems(snapshot, subRel, isExactFile: false);
                navEntries.Add((true, sub, null, $"📁 {sub.FolderName}/", pCount));
            }

            foreach (var lesson in current.Lessons.OrderBy(l => l.FileName, StringComparer.OrdinalIgnoreCase))
            {
                string fileRel = NormalizeRel(lesson.RelativePath);
                int pCount = CountScopeProblems(snapshot, fileRel, isExactFile: true);
                navEntries.Add((false, null, lesson, $"📄 {lesson.FileName}", pCount));
            }

            for (int i = 0; i < navEntries.Count; i++)
            {
                var e = navEntries[i];
                string status = e.Problems == 0 ? "✅ 0 пробл." : $"⚠️ {e.Problems} пробл.";
                writer.WriteLine($"  {i + 1,2}. {e.Label,-48} | {status}");
            }

            writer.WriteLine("-------------------------------------------------------------------------------------");
            writer.WriteLine("  [1..N] -> Влез в папка ИЛИ отвори одит на конкретен .md файл");
            writer.WriteLine("  [S]    -> Съкратен одит на ТЕКУЩАТА папка/домейн (по категории)");
            writer.WriteLine("  [F]    -> Пълен одит на ТЕКУЩАТА папка/домейн (всички проблеми по категории)");
            if (current.Parent != null)
                writer.WriteLine("  [..]   -> Едно ниво нагоре (към родителската папка)");
            writer.WriteLine("  [0]    -> Назад към менюто");
            writer.Write("👉 Избор: ");

            string input = (reader.ReadLine() ?? "").Trim();
            if (input == "0" || string.IsNullOrEmpty(input)) return;

            if (input == ".." && current.Parent != null)
            {
                current = current.Parent;
                continue;
            }

            if (input.Equals("s", StringComparison.OrdinalIgnoreCase))
            {
                PrintScopeReport(snapshot, displayScope, currentRel, isExactFile: false, fullDetail: false, writer);
                continue;
            }

            if (input.Equals("f", StringComparison.OrdinalIgnoreCase))
            {
                PrintScopeReport(snapshot, displayScope, currentRel, isExactFile: false, fullDetail: true, writer);
                continue;
            }

            if (int.TryParse(input, out int idx) && idx >= 1 && idx <= navEntries.Count)
            {
                var chosen = navEntries[idx - 1];
                if (chosen.IsFolder && chosen.Folder != null)
                {
                    current = chosen.Folder;
                }
                else if (chosen.Lesson != null)
                {
                    string fileRel = NormalizeRel(chosen.Lesson.RelativePath);
                    writer.Write("👉 Изглед за файла: [1] Съкратен (по категории) | [2] Пълен (всички проблеми по категории) [1/2]: ");
                    bool full = (reader.ReadLine() ?? "").Trim() == "2";
                    PrintScopeReport(snapshot, fileRel, fileRel, isExactFile: true, fullDetail: full, writer);
                }
            }
            else
            {
                writer.WriteLine("⚠️ Невалиден избор.");
            }
        }
    }

    private static void PrintCategoryFiltered(AuditCategoryBase cat, bool fullDetail, ConsoleWriter writer)
    {
        writer.WriteLine(new string('=', 100));
        writer.WriteLine($"🏷️  КАТЕГОРИЯ: {cat.DisplayName} ({cat.Slug}) | Проблемни: {cat.ProblemCount} / {cat.TotalCount} | Здраве: {cat.HealthPercent:F1}%");
        writer.WriteLine(new string('=', 100));

        if (cat.DetailRows.Count == 0)
        {
            writer.WriteLine("  ✅ Няма открити проблеми в тази категория.");
            writer.WriteLine();
            return;
        }

        if (!fullDetail)
        {
            var grouped = cat.DetailRows
                .GroupBy(r => GetFolderScope(r.Length > 0 ? r[0] : ""))
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

            writer.WriteLine($"  {"Домейн / Подпапка",-55} | {"Засегнати",10} | {"Проблеми",10}");
            writer.WriteLine("  " + new string('-', 81));
            foreach (var g in grouped)
            {
                int files = g.Select(r => r.Length > 0 ? r[0] : "").Distinct(StringComparer.OrdinalIgnoreCase).Count();
                writer.WriteLine($"  {Truncate(g.Key, 55),-55} | {files,10} | {g.Count(),10}");
            }
            writer.WriteLine("  " + new string('-', 81));
        }
        else
        {
            var byFile = cat.DetailRows
                .GroupBy(r => r.Length > 0 ? NormalizeRel(r[0]) : "")
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

            foreach (var fg in byFile)
            {
                writer.WriteLine($"  📄 {fg.Key} ({fg.Count()} бр.)");
                var subRows = fg
                    .Select(r => r.Length > 1 ? r.Skip(1).ToArray() : new[] { "Засегнат текущият елемент" })
                    .ToList();
                PrintConsoleSubTable(subRows, writer);
            }
        }
        writer.WriteLine();
    }

    private static void PrintScopeReport(
        UnifiedAuditSnapshot snapshot,
        string displayScope,
        string scopePrefix,
        bool isExactFile,
        bool fullDetail,
        ConsoleWriter writer)
    {
        writer.WriteLine();
        writer.WriteLine(new string('=', 100));
        writer.WriteLine($"🎯 ОДИТ ЗА ОБХВАТ: {displayScope} ({(fullDetail ? "ПЪЛЕН ПО КАТЕГОРИИ" : "СЪКРАТЕН ПО КАТЕГОРИИ")})");
        writer.WriteLine(new string('=', 100));

        int totalInScope = 0;

        if (!fullDetail)
        {
            writer.WriteLine($"  {"Категория",-44} | {"Код",-26} | {"Проблеми",10}");
            writer.WriteLine("  " + new string('-', 86));

            foreach (var cat in snapshot.AllCategories)
            {
                var matching = FilterRowsForScope(cat.DetailRows, scopePrefix, isExactFile);
                totalInScope += matching.Count;
                string mark = matching.Count == 0 ? "✅" : "⚠️";
                writer.WriteLine($"  {mark} {cat.DisplayName,-41} | {cat.Slug,-26} | {matching.Count,10}");
            }

            writer.WriteLine("  " + new string('-', 86));
            writer.WriteLine($"  {"ОБЩО ПРОБЛЕМИ В ИЗБРАНИЯ ОБХВАТ",-73} | {totalInScope,10}");
            writer.WriteLine();
            return;
        }

        // Пълен изглед — показва всички проблеми за избрания домейн/папка/файл, групирани по категория и подредени в таблици
        foreach (var cat in snapshot.AllCategories)
        {
            var matching = FilterRowsForScope(cat.DetailRows, scopePrefix, isExactFile);
            if (matching.Count == 0) continue;

            totalInScope += matching.Count;
            writer.WriteLine();
            writer.WriteLine($"  📌 КАТЕГОРИЯ: {cat.DisplayName} [{cat.Slug}] ({matching.Count} бр.)");
            writer.WriteLine("  " + new string('=', 96));

            if (isExactFile)
            {
                var subRows = matching
                    .Select(r => r.Length > 1 ? r.Skip(1).ToArray() : new[] { "Засегнат текущият файл" })
                    .ToList();
                PrintConsoleSubTable(subRows, writer);
            }
            else
            {
                var byFile = matching
                    .GroupBy(r => r.Length > 0 ? NormalizeRel(r[0]) : "")
                    .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

                foreach (var fg in byFile)
                {
                    writer.WriteLine($"     📄 {fg.Key} ({fg.Count()} бр.)");
                    var subRows = fg
                        .Select(r => r.Length > 1 ? r.Skip(1).ToArray() : new[] { "Проблем в папката/файла" })
                        .ToList();
                    PrintConsoleSubTable(subRows, writer);
                }
            }
        }

        if (totalInScope == 0)
            writer.WriteLine("  ✅ Отлично! Няма открити проблеми в нито една категория за избрания обхват.");

        writer.WriteLine();
    }

    private static void PrintConsoleSubTable(List<string[]> rows, ConsoleWriter writer)
    {
        if (rows.Count == 0) return;
        int colCount = rows.Max(r => r.Length);
        int[] maxCap = colCount == 3 ? new[] { 6, 44, 42 } : new[] { 85 };

        int[] widths = Enumerable.Range(0, colCount)
            .Select(c =>
            {
                int cap = c < maxCap.Length ? maxCap[c] : 40;
                int maxLen = rows.Max(r => c < r.Length ? (r[c] ?? "").Length : 0);
                return Math.Max(3, Math.Min(cap, maxLen));
            })
            .ToArray();

        string sep = "     " + new string('-', widths.Sum() + (widths.Length - 1) * 3);
        writer.WriteLine(sep);
        foreach (var r in rows)
        {
            var cells = Enumerable.Range(0, colCount).Select(i =>
            {
                string val = i < r.Length ? (r[i] ?? "") : "";
                if (val.Length > widths[i]) val = val[..(widths[i] - 1)] + "…";
                return val.PadRight(widths[i]);
            });
            writer.WriteLine("     " + string.Join(" | ", cells));
        }
        writer.WriteLine(sep);
    }

    private static int CountScopeProblems(UnifiedAuditSnapshot snapshot, string scopePrefix, bool isExactFile)
        => snapshot.AllCategories.Sum(cat => FilterRowsForScope(cat.DetailRows, scopePrefix, isExactFile).Count);

    private static List<string[]> FilterRowsForScope(IReadOnlyList<string[]> rows, string scopePrefix, bool isExactFile)
    {
        if (string.IsNullOrEmpty(scopePrefix))
            return rows.ToList();

        return rows.Where(r =>
        {
            if (r.Length == 0) return false;
            string itemPath = NormalizeRel(r[0]);
            if (isExactFile)
                return itemPath.Equals(scopePrefix, StringComparison.OrdinalIgnoreCase);

            return itemPath.Equals(scopePrefix, StringComparison.OrdinalIgnoreCase)
                || itemPath.StartsWith(scopePrefix + "/", StringComparison.OrdinalIgnoreCase);
        }).ToList();
    }

    private static UnifiedAuditSnapshot EnsureFreshSnapshot(
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        ref FolderNode? rootTree)
    {
        LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
        rootTree ??= TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        string ts = ConsoleReportPreviewer.GetTimestamp();
        return UnifiedAuditEngine.Run(rootTree, stats, paths.RootNotesDir, paths.ReportsDir, cfg, ts);
    }

    private static List<AuditCategoryBase> ParseCategorySelection(string raw, IReadOnlyList<AuditCategoryBase> all)
    {
        if (raw.Equals("all", StringComparison.OrdinalIgnoreCase) || raw == "*")
            return all.ToList();

        var result = new List<AuditCategoryBase>();
        foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(part, out int num) && num >= 1 && num <= all.Count)
            {
                var cat = all[num - 1];
                if (!result.Contains(cat)) result.Add(cat);
            }
        }
        return result;
    }

    private static string GetFolderScope(string relPath)
    {
        string norm = NormalizeRel(relPath);
        int lastSlash = norm.LastIndexOf('/');
        return lastSlash > 0 ? norm[..lastSlash] : norm;
    }

    private static string NormalizeRel(string p)
        => (p ?? "").Replace('\\', '/').Trim('/');

    private static string Truncate(string s, int max)
        => s.Length <= max ? s : s[..(max - 1)] + "…";
}
