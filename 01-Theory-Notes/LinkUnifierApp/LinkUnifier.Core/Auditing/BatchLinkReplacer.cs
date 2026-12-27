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
        HashSet<int> handledIds,
        IReader? reader = null,
        IWriter? writer = null)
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

        writer?.WriteLine();
        writer?.WriteLine("=====================================================================================");
        writer?.WriteLine($"   Счупен линк:   {currentIssue.OriginalLink}");
        writer?.WriteLine($"   Правилен линк: {currentIssue.ProposedReplacement}");
        writer?.WriteLine("   Отнася се за:");
        writer?.WriteLine($"     • Текуща папка ({DisplayScope(currentFolder)}): {inFolder} съвпадения");
        writer?.WriteLine($"     • Текущ домейн ({DisplayScope(currentDomain)}): {inDomain} съвпадения");
        writer?.WriteLine($"     • Цялата библиотека: {candidates.Count} съвпадения");
        writer?.WriteLine("-------------------------------------------------------------------------------------");
        writer?.WriteLine("   Засегнати файлове:");

        foreach (var fg in candidates
            .GroupBy(i => NormalizeRel(i.RelativeFile), StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            string lineNums = string.Join(", ", fg.Select(x => x.LineNumber).Distinct().OrderBy(n => n));
            writer?.WriteLine($"     • {fg.Key} (редове: {lineNums})");
        }

        writer?.WriteLine("-------------------------------------------------------------------------------------");
        writer?.WriteLine("   Как искаш да приложиш замяната?");
        writer?.WriteLine("     1. Масово навсякъде (всички показани файлове наведнъж)");
        writer?.WriteLine("     2. Файл по файл (пита за всеки файл поотделно)");
        writer?.WriteLine("     3. Папка по папка (пита за всяка папка поотделно)");
        writer?.WriteLine("     4. Домейн по домейн (пита за всеки домейн поотделно)");
        writer?.WriteLine("     0. Отказ");
        writer?.Write("   ?? Избор [0-4]: ");

        string choice = reader?.ReadLine()?.Trim() ?? "0";
        if (choice == "0" || string.IsNullOrEmpty(choice))
            return 0;

        return choice switch
        {
            "1" => ApplyIssueBatch(rootNotesDir, stats, candidates, allIssues, fileLinesCache, modifiedFiles, handledIds, writer),
            "2" => ApplyGroupedWithPrompt(
                rootNotesDir,
                stats,
                candidates,
                allIssues,
                i => NormalizeRel(i.RelativeFile),
                "Файл",
                fileLinesCache,
                modifiedFiles,
                handledIds,
                reader,
                writer),
            "3" => ApplyGroupedWithPrompt(
                rootNotesDir,
                stats,
                candidates,
                allIssues,
                i => DisplayScope(GetParentFolder(NormalizeRel(i.RelativeFile))),
                "Папка",
                fileLinesCache,
                modifiedFiles,
                handledIds,
                reader,
                writer),
            "4" => ApplyGroupedWithPrompt(
                rootNotesDir,
                stats,
                candidates,
                allIssues,
                i => DisplayScope(GetDomain(NormalizeRel(i.RelativeFile))),
                "Домейн",
                fileLinesCache,
                modifiedFiles,
                handledIds,
                reader,
                writer),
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
        HashSet<int> handledIds,
        IReader? reader,
        IWriter? writer)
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

            writer?.WriteLine();
            writer?.WriteLine($"   {groupLabel}: {grp.Key} ({groupItems.Count} съвпадения в {filesInGroup.Count} файла)");
            foreach (var f in filesInGroup)
                writer?.WriteLine($"     - {f}");

            writer?.Write("   ?? Да приложа ли замяната тук? [y = да / n = пропусни / q = спри]: ");
            string answer = (reader?.ReadLine() ?? "").Trim().ToLowerInvariant();

            if (answer == "q")
                break;

            if (answer is "y" or "yes" or "д" or "да")
                totalUpdated += ApplyIssueBatch(rootNotesDir, stats, groupItems, allIssues, fileLinesCache, modifiedFiles, handledIds, writer);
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
        HashSet<int> handledIds,
        IWriter? writer)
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

        writer?.WriteLine($"   ? Приложени замени: {updated}");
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
