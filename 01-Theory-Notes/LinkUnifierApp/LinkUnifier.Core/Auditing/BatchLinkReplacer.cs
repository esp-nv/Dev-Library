namespace LinkUnifier;

public static class BatchLinkReplacer
{
    public static int ApplySameLinkWithPreview(
        string rootNotesDir,
        AuditStats stats,
        LinkIssue currentIssue,
        IReadOnlyList<LinkIssue> allIssues,
        Dictionary<string, List<string>> fileLinesCache,
        HashSet<string> modifiedFiles,
        HashSet<int> handledIds)
    {
        string currentRel = NormalizeRel(currentIssue.RelativeFile);
        string currentFolder = GetParentFolder(currentRel);
        string currentDomain = GetDomain(currentRel);

        var candidates = allIssues
            .Where(i =>
                !handledIds.Contains(i.Id) &&
                string.Equals(i.OriginalLink, currentIssue.OriginalLink, StringComparison.Ordinal) &&
                string.Equals(i.ProposedReplacement, currentIssue.ProposedReplacement, StringComparison.Ordinal))
            .ToList();

        int inFolder = candidates.Count(i => IsInsideScope(i.RelativeFile, currentFolder));
        int inDomain = candidates.Count(i => IsInsideScope(i.RelativeFile, currentDomain));

        Console.WriteLine();
        Console.WriteLine("=====================================================================================");
        Console.WriteLine($"   Счупен линк:   {currentIssue.OriginalLink}");
        Console.WriteLine($"   Правилен линк: {currentIssue.ProposedReplacement}");
        Console.WriteLine("   Отнася се за:");
        Console.WriteLine($"     • Текуща папка ({DisplayScope(currentFolder)}): {inFolder} съвпадения");
        Console.WriteLine($"     • Текущ домейн ({DisplayScope(currentDomain)}): {inDomain} съвпадения");
        Console.WriteLine($"     • Цялата библиотека: {candidates.Count} съвпадения");
        Console.WriteLine("-------------------------------------------------------------------------------------");
        Console.WriteLine("   Засегнати файлове:");

        foreach (var fg in candidates
            .GroupBy(i => NormalizeRel(i.RelativeFile), StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            string lineNums = string.Join(", ", fg.Select(x => x.LineNumber).Distinct().OrderBy(n => n));
            Console.WriteLine($"     • {fg.Key} (редове: {lineNums})");
        }

        Console.WriteLine("-------------------------------------------------------------------------------------");
        Console.WriteLine("   Как искаш да приложиш замяната?");
        Console.WriteLine("     1. Масово навсякъде (всички показани файлове наведнъж)");
        Console.WriteLine("     2. Файл по файл (пита за всеки файл поотделно)");
        Console.WriteLine("     3. Папка по папка (пита за всяка папка поотделно)");
        Console.WriteLine("     4. Домейн по домейн (пита за всеки домейн поотделно)");
        Console.WriteLine("     0. Отказ");
        Console.Write("   ?? Избор [0-4]: ");

        string choice = Console.ReadLine()?.Trim() ?? "0";
        if (choice == "0" || string.IsNullOrEmpty(choice))
            return 0;

        return choice switch
        {
            "1" => ApplyIssueBatch(rootNotesDir, stats, candidates, allIssues, fileLinesCache, modifiedFiles, handledIds),
            "2" => ApplyGroupedWithPrompt(
                rootNotesDir,
                stats,
                candidates,
                allIssues,
                i => NormalizeRel(i.RelativeFile),
                "Файл",
                fileLinesCache,
                modifiedFiles,
                handledIds),
            "3" => ApplyGroupedWithPrompt(
                rootNotesDir,
                stats,
                candidates,
                allIssues,
                i => DisplayScope(GetParentFolder(NormalizeRel(i.RelativeFile))),
                "Папка",
                fileLinesCache,
                modifiedFiles,
                handledIds),
            "4" => ApplyGroupedWithPrompt(
                rootNotesDir,
                stats,
                candidates,
                allIssues,
                i => DisplayScope(GetDomain(NormalizeRel(i.RelativeFile))),
                "Домейн",
                fileLinesCache,
                modifiedFiles,
                handledIds),
            _ => 0
        };
    }

    private static int ApplyGroupedWithPrompt(
        string rootNotesDir,
        AuditStats stats,
        List<LinkIssue> candidates,
        IReadOnlyList<LinkIssue> allIssues,
        Func<LinkIssue, string> groupKeySelector,
        string groupLabel,
        Dictionary<string, List<string>> fileLinesCache,
        HashSet<string> modifiedFiles,
        HashSet<int> handledIds)
    {
        int totalUpdated = 0;

        foreach (var grp in candidates
            .GroupBy(groupKeySelector, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            var groupItems = grp.ToList();
            var filesInGroup = groupItems
                .Select(i => NormalizeRel(i.RelativeFile))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToList();

            Console.WriteLine();
            Console.WriteLine($"   {groupLabel}: {grp.Key} ({groupItems.Count} съвпадения в {filesInGroup.Count} файла)");
            foreach (var f in filesInGroup)
                Console.WriteLine($"     - {f}");

            Console.Write("   ?? Да приложа ли замяната тук? [y = да / n = пропусни / q = спри]: ");
            string answer = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();

            if (answer == "q")
                break;

            if (answer is "y" or "yes" or "д" or "да")
                totalUpdated += ApplyIssueBatch(rootNotesDir, stats, groupItems, allIssues, fileLinesCache, modifiedFiles, handledIds);
        }

        return totalUpdated;
    }

    private static int ApplyIssueBatch(
        string rootNotesDir,
        AuditStats stats,
        List<LinkIssue> batch,
        IReadOnlyList<LinkIssue> allIssues,
        Dictionary<string, List<string>> fileLinesCache,
        HashSet<string> modifiedFiles,
        HashSet<int> handledIds)
    {
        int updated = 0;

        foreach (var item in batch)
        {
            if (handledIds.Contains(item.Id))
                continue;

            string fullPath = Path.Combine(rootNotesDir, item.RelativeFile.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(fullPath))
                continue;

            if (!fileLinesCache.TryGetValue(fullPath, out var lines))
            {
                lines = File.ReadAllLines(fullPath).ToList();
                fileLinesCache[fullPath] = lines;
            }

            int idx = item.LineNumber - 1;
            if (idx < 0 || idx >= lines.Count || lines[idx] == "__DELETE_LINE__")
                continue;

            string currentLine = lines[idx];
            bool isNavLine = NavigationLineHelper.IsNavigationLine(currentLine);
            string updatedLine = isNavLine
                ? NavigationLineHelper.BuildFullNavigationReplacement(currentLine, fullPath, rootNotesDir, item.OriginalLink, item.ProposedReplacement)
                : AuditLineTextHelper.ReplaceFirst(currentLine, item.OriginalLink, item.ProposedReplacement);

            if (updatedLine == currentLine)
                continue;

            lines[idx] = updatedLine;
            modifiedFiles.Add(fullPath);
            handledIds.Add(item.Id);
            if (isNavLine)
                NavigationLineHelper.MarkSameLineHandled(allIssues, item, handledIds);

            stats.ApprovedLog.Add($"[МАСОВ ЛИНК] [{item.RelativeFile}:{item.LineNumber}] {currentLine.Trim()} -> {updatedLine.Trim()}");
            updated++;
        }

        Console.WriteLine($"   ? Приложени замени: {updated}");
        return updated;
    }

    private static string NormalizeRel(string path)
        => (path ?? "").Replace('\\', '/').Trim('/');

    private static string GetParentFolder(string relPath)
    {
        int slash = relPath.LastIndexOf('/');
        return slash > 0 ? relPath[..slash] : "";
    }

    private static string GetDomain(string relPath)
    {
        int slash = relPath.IndexOf('/');
        return slash > 0 ? relPath[..slash] : relPath;
    }

    private static string DisplayScope(string scope)
        => string.IsNullOrEmpty(scope) ? "(Корен)" : scope;

    private static bool IsInsideScope(string relativeFile, string scopePrefix)
    {
        if (string.IsNullOrEmpty(scopePrefix))
            return true;

        string norm = NormalizeRel(relativeFile);
        return norm.Equals(scopePrefix, StringComparison.OrdinalIgnoreCase)
            || norm.StartsWith(scopePrefix + "/", StringComparison.OrdinalIgnoreCase);
    }
}
