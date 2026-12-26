using System.Text;

namespace LinkUnifier;

public static class InteractiveAuditRunner
{
    private static readonly UTF8Encoding Utf8NoBom = new(false);

    public static void Run(
        string rootNotesDir,
        AuditStats stats,
        LinkUnifierConfig cfg,
        bool anchorsOnly = false,
        bool missingFilesOnly = false)
    {
        LinkScanner.ScanAll(rootNotesDir, stats, cfg);

        IEnumerable<LinkIssue> filtered = ReadIssuesFromStats(stats);

        if (anchorsOnly)
        {
            filtered = filtered.Where(i =>
                i.OriginalLink.Contains('#', StringComparison.Ordinal) ||
                i.Reason.Contains("котва", StringComparison.OrdinalIgnoreCase) ||
                i.Reason.Contains("anchor", StringComparison.OrdinalIgnoreCase));
        }

        if (missingFilesOnly)
        {
            filtered = filtered.Where(i =>
                i.Reason.Contains("не съществува", StringComparison.OrdinalIgnoreCase) ||
                i.Reason.Contains("липсва", StringComparison.OrdinalIgnoreCase) ||
                i.Reason.Contains("missing", StringComparison.OrdinalIgnoreCase));
        }

        Run(rootNotesDir, stats, filtered.ToList(), cfg);
    }

    private static IEnumerable<LinkIssue> ReadIssuesFromStats(AuditStats stats)
    {
        var type = stats.GetType();

        foreach (var prop in type.GetProperties())
        {
            if (prop.GetValue(stats) is IEnumerable<LinkIssue> list)
                return list;
        }

        foreach (var field in type.GetFields())
        {
            if (field.GetValue(stats) is IEnumerable<LinkIssue> list)
                return list;
        }

        return Array.Empty<LinkIssue>();
    }



    public static void Run(
        string rootNotesDir,
        AuditStats stats,
        IReadOnlyList<LinkIssue> allIssues,
        LinkUnifierConfig? cfg = null)
    {
        var fileLinesCache = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        var modifiedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var handledIds = new HashSet<int>();
        bool approveAllRemaining = false;

        foreach (var issue in allIssues)
        {
            if (handledIds.Contains(issue.Id))
                continue;

            string fullPath = Path.Combine(rootNotesDir, issue.RelativeFile.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(fullPath))
                continue;

            if (!fileLinesCache.TryGetValue(fullPath, out var lines))
            {
                lines = File.ReadAllLines(fullPath).ToList();
                fileLinesCache[fullPath] = lines;
            }

            int idx = issue.LineNumber - 1;
            if (idx < 0 || idx >= lines.Count || lines[idx] == "__DELETE_LINE__")
                continue;

            string currentLine = lines[idx];
            bool isNavLine = NavigationLineHelper.IsNavigationLine(currentLine);
            string proposedLine = isNavLine
                ? NavigationLineHelper.BuildFullNavigationReplacement(
                    currentLine,
                    fullPath,
                    rootNotesDir,
                    issue.OriginalLink,
                    issue.ProposedReplacement)
                : AuditLineTextHelper.ReplaceFirst(currentLine, issue.OriginalLink, issue.ProposedReplacement);

            if (approveAllRemaining)
            {
                lines[idx] = proposedLine;
                modifiedFiles.Add(fullPath);
                handledIds.Add(issue.Id);
                if (isNavLine)
                    NavigationLineHelper.MarkSameLineHandled(allIssues, issue, handledIds);

                stats.ApprovedLog.Add($"[АВТО] [{issue.RelativeFile}:{issue.LineNumber}] {currentLine.Trim()} -> {proposedLine.Trim()}");
                continue;
            }

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("================================================================================");
                Console.WriteLine($"📄 Файл: {issue.RelativeFile} (ред {issue.LineNumber})");
                Console.WriteLine($"   Причина:       {issue.Reason}");
                Console.WriteLine("--------------------------------------------------------------------------------");

                Console.WriteLine($"   Преди: {currentLine.Trim()}");
                Console.WriteLine("   - - - - - - - - - - - - - - - - - - - -");

                var linkPairs = NavigationLineHelper.GetLineLinkPairs(
                    currentLine,
                    fullPath,
                    rootNotesDir,
                    issue.OriginalLink,
                    issue.ProposedReplacement);

                for (int p = 0; p < linkPairs.Count; p++)
                {
                    if (p > 0)
                        Console.WriteLine("   - - - - - - - - - - - - - - - - - - - -");

                    var pair = linkPairs[p];
                    string cleanFixed = pair.FixedLink
                        .Replace(" *(в разработка)*", "", StringComparison.Ordinal)
                        .Trim();

                    Console.WriteLine($"   {p + 1}. Счупен линк:   {pair.BrokenLink}");
                    Console.WriteLine($"   -> Правилен линк: {cleanFixed}");
                }



                Console.WriteLine("--------------------------------------------------------------------------------");
                Console.WriteLine("   1. Одобри предложението");
                Console.WriteLine("   2. Пропусни");
                Console.WriteLine("   3. Маркирай *(в разработка)* (без линк)");
                Console.WriteLine("   4. Промени САМО пътя (избор от топ 5 файла или свой път)");
                Console.WriteLine("   5. Промени И текста [текст], И пътя (път)");
                Console.WriteLine("   6. Изтрий целия ред");
                Console.WriteLine("   7. Одобри всички останали до края");
                Console.WriteLine("   8. Отвори отново файла във VS Code на този ред");
                Console.WriteLine("   9. Поправи САМО този линк в други файлове (масово / файл / папка / домейн)");
                Console.WriteLine("   0. Спри одита");
                Console.Write("   👉 Избор (0-9): ");

                string choice = Console.ReadLine()?.Trim() ?? "2";
                Console.WriteLine("--------------------------------------------------------------------------------");

                switch (choice)
                {
                    case "0":
                        goto FinishAudit;

                    case "1":
                        lines[idx] = proposedLine;
                        modifiedFiles.Add(fullPath);
                        handledIds.Add(issue.Id);
                        if (isNavLine)
                            NavigationLineHelper.MarkSameLineHandled(allIssues, issue, handledIds);

                        stats.ApprovedLog.Add($"[ОДОБРЕН] [{issue.RelativeFile}:{issue.LineNumber}] {currentLine.Trim()} -> {proposedLine.Trim()}");
                        Console.WriteLine($"   ✅ Приложено: {lines[idx].Trim()}");
                        break;

                    case "2":
                        handledIds.Add(issue.Id);
                        stats.SkippedLog.Add($"[{issue.RelativeFile}:{issue.LineNumber}] {issue.OriginalLink}");
                        break;

                    case "3":
                        {
                            string markerLink = $"{issue.LinkText} *(в разработка)*";
                            lines[idx] = AuditLineTextHelper.ReplaceFirst(currentLine, issue.OriginalLink, markerLink);
                            modifiedFiles.Add(fullPath);
                            handledIds.Add(issue.Id);
                            stats.ApprovedLog.Add($"[В РАЗРАБОТКА] [{issue.RelativeFile}:{issue.LineNumber}] {issue.OriginalLink} -> {markerLink}");
                            Console.WriteLine($"   ✅ Приложено: {lines[idx].Trim()}");
                            break;
                        }

                    case "4":
                        {
                            string chosenPath = AuditLineTextHelper.PickOrEnterPath(fullPath, issue.LinkTarget, rootNotesDir);
                            if (!string.IsNullOrWhiteSpace(chosenPath))
                            {
                                string customLink = $"[{issue.LinkText}]({chosenPath})";
                                lines[idx] = AuditLineTextHelper.ReplaceFirst(currentLine, issue.OriginalLink, customLink);
                                modifiedFiles.Add(fullPath);
                                handledIds.Add(issue.Id);
                                stats.ApprovedLog.Add($"[ПЪТ] [{issue.RelativeFile}:{issue.LineNumber}] {issue.OriginalLink} -> {customLink}");
                                Console.WriteLine($"   ✅ Приложено: {lines[idx].Trim()}");
                            }
                            break;
                        }

                    case "5":
                        {
                            Console.WriteLine($"   💡 Пример за префикс + текст: '02-00. Intro to Big O' (Enter запазва '{issue.LinkText}')");
                            Console.Write("   ✏️ Нов текст: ");
                            string newText = Console.ReadLine()?.Trim() ?? "";
                            if (string.IsNullOrEmpty(newText))
                                newText = issue.LinkText;

                            string chosenPath = AuditLineTextHelper.PickOrEnterPath(fullPath, issue.LinkTarget, rootNotesDir);
                            if (!string.IsNullOrWhiteSpace(chosenPath))
                            {
                                string customLink = $"[{newText}]({chosenPath})";
                                lines[idx] = AuditLineTextHelper.ReplaceFirst(currentLine, issue.OriginalLink, customLink);
                                modifiedFiles.Add(fullPath);
                                handledIds.Add(issue.Id);
                                stats.ApprovedLog.Add($"[ТЕКСТ+ПЪТ] [{issue.RelativeFile}:{issue.LineNumber}] {issue.OriginalLink} -> {customLink}");
                                Console.WriteLine($"   ✅ Приложено: {lines[idx].Trim()}");
                            }
                            break;
                        }

                    case "6":
                        stats.DeletedLinesLog.Add($"[{issue.RelativeFile}:{issue.LineNumber}] {currentLine.Trim()}");
                        lines[idx] = "__DELETE_LINE__";
                        modifiedFiles.Add(fullPath);
                        handledIds.Add(issue.Id);
                        Console.WriteLine("   🗑️ Редът е маркиран за изтриване.");
                        break;

                    case "7":
                        approveAllRemaining = true;
                        lines[idx] = proposedLine;
                        modifiedFiles.Add(fullPath);
                        handledIds.Add(issue.Id);
                        if (isNavLine)
                            NavigationLineHelper.MarkSameLineHandled(allIssues, issue, handledIds);

                        stats.ApprovedLog.Add($"[АВТО] [{issue.RelativeFile}:{issue.LineNumber}] {currentLine.Trim()} -> {proposedLine.Trim()}");
                        Console.WriteLine($"   ✅ Приложено: {lines[idx].Trim()}");
                        break;

                    case "8":
                        AuditLineTextHelper.OpenInVsCode(fullPath, issue.LineNumber);
                        continue;

                    case "9":
                        BatchLinkReplacer.ApplySameLinkWithPreview(
                            rootNotesDir,
                            stats,
                            issue,
                            allIssues,
                            fileLinesCache,
                            modifiedFiles,
                            handledIds);
                        break;

                    default:
                        handledIds.Add(issue.Id);
                        stats.SkippedLog.Add($"[{issue.RelativeFile}:{issue.LineNumber}] {issue.OriginalLink}");
                        break;
                }

                break;
            }

        }

    FinishAudit:
        foreach (var file in modifiedFiles)
        {
            var cleaned = fileLinesCache[file].Where(l => l != "__DELETE_LINE__").ToList();
            File.WriteAllLines(file, cleaned, Utf8NoBom);
        }

        if (cfg != null)
            LinkScanner.ScanAll(rootNotesDir, stats, cfg);

        Console.WriteLine($"\n✅ Обновени файлове: {modifiedFiles.Count} (общо одобрени записи в сесията: {stats.ApprovedLog.Count})");

        if (modifiedFiles.Count > 0)
        {
            Console.WriteLine($"   📂 Активна папка на бележките: {Path.GetFullPath(rootNotesDir)}");
            foreach (var f in modifiedFiles)
            {
                Console.WriteLine($"   📝 {Path.GetRelativePath(rootNotesDir, f).Replace('\\', '/')}");
                Console.WriteLine($"      Пълен път: {Path.GetFullPath(f)}");
            }

            Console.Write("👉 Искаш ли да отворя променените файлове във VS Code за преглед? (y/n): ");
            if ((Console.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
            {
                foreach (var f in modifiedFiles)
                    AuditLineTextHelper.OpenInVsCode(f, 1);
            }
        }
    }
}
